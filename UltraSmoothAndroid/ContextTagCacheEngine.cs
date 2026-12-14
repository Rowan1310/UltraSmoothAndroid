using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace UltraSmoothAndroid;

internal static class ContextTagCacheEngine
{
    private static readonly object CacheLock = new();

    private static readonly Dictionary<string, bool> Cache =
        new(StringComparer.Ordinal);

    private static readonly Queue<string> CacheOrder = new();

    private static bool Enabled;

    private static int MaxEntries = 4096;

    private static long Hits;
    private static long Misses;

    public static void Configure(bool enabled, int maxEntries)
    {
        Enabled = enabled;
        MaxEntries = Math.Clamp(maxEntries, 128, 32768);

        Clear();
    }

    public static bool Prefix(
        IList<string> requiredTags,
        HashSet<string> actualTags,
        ref bool __result,
        out string? __state)
    {
        __state = null;

        if (!Enabled)
            return true;

        if (requiredTags == null || actualTags == null)
            return true;

        string key;

        try
        {
            key = BuildKey(requiredTags, actualTags);
        }
        catch
        {
            return true;
        }

        lock (CacheLock)
        {
            if (Cache.TryGetValue(key, out bool cachedResult))
            {
                Interlocked.Increment(ref Hits);

                __result = cachedResult;

                return false;
            }
        }

        Interlocked.Increment(ref Misses);

        __state = key;

        return true;
    }

    public static void Postfix(
        bool __result,
        string? __state)
    {
        if (!Enabled || string.IsNullOrEmpty(__state))
            return;

        Store(__state, __result);
    }

    private static string BuildKey(
        IList<string> requiredTags,
        HashSet<string> actualTags)
    {
        var builder = new StringBuilder();

        builder.Append("R:");
        builder.Append(requiredTags.Count);
        builder.Append(':');

        // Urutan requiredTags dipertahankan.
        foreach (string? tag in requiredTags)
        {
            AppendValue(builder, tag);
        }

        builder.Append("|A:");
        builder.Append(actualTags.Count);
        builder.Append(':');

        // HashSet tidak memiliki urutan tetap.
        // Urutkan agar isi yang sama menghasilkan kunci sama.
        foreach (string? tag in actualTags.OrderBy(
            value => value,
            StringComparer.Ordinal))
        {
            AppendValue(builder, tag);
        }

        return builder.ToString();
    }

    private static void AppendValue(
        StringBuilder builder,
        string? value)
    {
        if (value == null)
        {
            builder.Append("-1:");
            return;
        }

        builder.Append(value.Length);
        builder.Append(':');
        builder.Append(value);
        builder.Append(';');
    }

    private static void Store(
        string key,
        bool result)
    {
        lock (CacheLock)
        {
            if (Cache.ContainsKey(key))
                return;

            while (Cache.Count >= MaxEntries &&
                   CacheOrder.Count > 0)
            {
                string oldest = CacheOrder.Dequeue();

                Cache.Remove(oldest);
            }

            Cache[key] = result;

            CacheOrder.Enqueue(key);
        }
    }

    public static void Clear()
    {
        lock (CacheLock)
        {
            Cache.Clear();
            CacheOrder.Clear();
        }
    }

    public static (
        long Hits,
        long Misses,
        int Entries
    ) GetStatistics()
    {
        int entries;

        lock (CacheLock)
        {
            entries = Cache.Count;
        }

        return (
            Interlocked.Read(ref Hits),
            Interlocked.Read(ref Misses),
            entries
        );
    }
}