
using System;
using System.Collections.Generic;
using System.Threading;

namespace UltraSmoothAndroid;

internal static class ContextTagCacheEngine
{
    internal readonly struct CacheKey : IEquatable<CacheKey>
    {
        public readonly int RequiredCount;
        public readonly int ActualCount;
        public readonly int RequiredHash;
        public readonly int ActualSum;
        public readonly int ActualXor;

        public CacheKey(
            int requiredCount,
            int actualCount,
            int requiredHash,
            int actualSum,
            int actualXor)
        {
            RequiredCount = requiredCount;
            ActualCount = actualCount;
            RequiredHash = requiredHash;
            ActualSum = actualSum;
            ActualXor = actualXor;
        }

        public bool Equals(CacheKey other)
        {
            return RequiredCount == other.RequiredCount
                && ActualCount == other.ActualCount
                && RequiredHash == other.RequiredHash
                && ActualSum == other.ActualSum
                && ActualXor == other.ActualXor;
        }

        public override bool Equals(object? obj)
        {
            return obj is CacheKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = RequiredHash;
                hash = (hash * 397) ^ RequiredCount;
                hash = (hash * 397) ^ ActualCount;
                hash = (hash * 397) ^ ActualSum;
                hash = (hash * 397) ^ ActualXor;
                return hash;
            }
        }
    }

    private sealed class CacheEntry
    {
        public required string?[] RequiredTags { get; init; }
        public required HashSet<string> ActualTags { get; init; }
        public required bool Result { get; init; }
    }

    internal sealed class CacheState
    {
        public required CacheKey Key { get; init; }
        public required string?[] RequiredTags { get; init; }
        public required HashSet<string> ActualTags { get; init; }
    }

    private const int MinimumRequiredTagsForCache = 4;
    private const int MaximumActualTagsForCache = 64;

    private static readonly object CacheLock = new();

    private static readonly Dictionary<CacheKey, List<CacheEntry>> Cache = new();

    private static readonly Queue<(CacheKey Key, CacheEntry Entry)> CacheOrder = new();

    private static bool Enabled;
    private static int MaxEntries = 4096;
    private static int EntryCount;

    private static long Hits;
    private static long Misses;
    private static long Bypasses;

    public static void Configure(bool enabled, int maxEntries)
    {
        Enabled = enabled;
        MaxEntries = Math.Clamp(maxEntries, 128, 32768);
        Clear();
    }

    internal static bool Prefix(
        IList<string> requiredTags,
        HashSet<string> actualTags,
        ref bool __result,
        out CacheState? __state)
    {
        __state = null;

        if (!Enabled || requiredTags == null || actualTags == null)
            return true;

        int requiredCount = requiredTags.Count;
        int actualCount = actualTags.Count;

        // Permintaan sederhana lebih murah dikerjakan langsung oleh Stardew.
        // Hindari biaya hashing dan validasi cache untuk kasus ini.
        if (requiredCount < MinimumRequiredTagsForCache
            || actualCount > MaximumActualTagsForCache)
        {
            Interlocked.Increment(ref Bypasses);
            return true;
        }

        CacheKey key = CreateKey(requiredTags, actualTags);

        lock (CacheLock)
        {
            if (Cache.TryGetValue(key, out List<CacheEntry>? entries))
            {
                foreach (CacheEntry entry in entries)
                {
                    if (!Matches(entry, requiredTags, actualTags))
                        continue;

                    Interlocked.Increment(ref Hits);
                    __result = entry.Result;
                    return false;
                }
            }
        }

        Interlocked.Increment(ref Misses);

        __state = new CacheState
        {
            Key = key,
            RequiredTags = CopyRequiredTags(requiredTags),
            ActualTags = CopyActualTags(actualTags)
        };

        return true;
    }

    internal static void Postfix(
        bool __result,
        CacheState? __state)
    {
        if (!Enabled || __state == null)
            return;

        var entry = new CacheEntry
        {
            RequiredTags = __state.RequiredTags,
            ActualTags = __state.ActualTags,
            Result = __result
        };

        lock (CacheLock)
        {
            if (!Cache.TryGetValue(__state.Key, out List<CacheEntry>? entries))
            {
                entries = new List<CacheEntry>();
                Cache[__state.Key] = entries;
            }

            foreach (CacheEntry existing in entries)
            {
                if (SnapshotsEqual(existing, entry))
                    return;
            }

            entries.Add(entry);
            CacheOrder.Enqueue((__state.Key, entry));
            EntryCount++;

            while (EntryCount > MaxEntries && CacheOrder.Count > 0)
            {
                var oldest = CacheOrder.Dequeue();

                if (!Cache.TryGetValue(oldest.Key, out List<CacheEntry>? bucket))
                    continue;

                if (!bucket.Remove(oldest.Entry))
                    continue;

                EntryCount--;

                if (bucket.Count == 0)
                    Cache.Remove(oldest.Key);
            }
        }
    }

    private static CacheKey CreateKey(
        IList<string> requiredTags,
        HashSet<string> actualTags)
    {
        unchecked
        {
            int requiredHash = 17;

            for (int i = 0; i < requiredTags.Count; i++)
            {
                string? tag = requiredTags[i];

                int tagHash = tag == null
                    ? 0
                    : StringComparer.Ordinal.GetHashCode(tag);

                requiredHash = (requiredHash * 31) + tagHash;
            }

            int actualSum = 0;
            int actualXor = 0;

            foreach (string tag in actualTags)
            {
                int value = StringComparer.Ordinal.GetHashCode(tag);

                actualSum += value;

                int mixed = (value << 13) | (int)((uint)value >> 19);
                actualXor ^= mixed;
            }

            return new CacheKey(
                requiredTags.Count,
                actualTags.Count,
                requiredHash,
                actualSum,
                actualXor
            );
        }
    }

    private static string?[] CopyRequiredTags(IList<string> source)
    {
        var copy = new string?[source.Count];

        for (int i = 0; i < source.Count; i++)
            copy[i] = source[i];

        return copy;
    }

    private static HashSet<string> CopyActualTags(HashSet<string> source)
    {
        return new HashSet<string>(source, StringComparer.Ordinal);
    }

    private static bool Matches(
        CacheEntry entry,
        IList<string> requiredTags,
        HashSet<string> actualTags)
    {
        if (entry.RequiredTags.Length != requiredTags.Count
            || entry.ActualTags.Count != actualTags.Count)
            return false;

        for (int i = 0; i < requiredTags.Count; i++)
        {
            if (!StringComparer.Ordinal.Equals(
                entry.RequiredTags[i],
                requiredTags[i]))
                return false;
        }

        foreach (string tag in actualTags)
        {
            if (!entry.ActualTags.Contains(tag))
                return false;
        }

        return true;
    }

    private static bool SnapshotsEqual(
        CacheEntry first,
        CacheEntry second)
    {
        if (first.RequiredTags.Length != second.RequiredTags.Length
            || first.ActualTags.Count != second.ActualTags.Count)
            return false;

        for (int i = 0; i < first.RequiredTags.Length; i++)
        {
            if (!StringComparer.Ordinal.Equals(
                first.RequiredTags[i],
                second.RequiredTags[i]))
                return false;
        }

        return first.ActualTags.SetEquals(second.ActualTags);
    }

    public static void Clear()
    {
        lock (CacheLock)
        {
            Cache.Clear();
            CacheOrder.Clear();
            EntryCount = 0;
        }

        Interlocked.Exchange(ref Hits, 0);
        Interlocked.Exchange(ref Misses, 0);
        Interlocked.Exchange(ref Bypasses, 0);
    }

    public static (long Hits, long Misses, int Entries) GetStatistics()
    {
        int entries;

        lock (CacheLock)
            entries = EntryCount;

        return (
            Interlocked.Read(ref Hits),
            Interlocked.Read(ref Misses),
            entries
        );
    }
}
