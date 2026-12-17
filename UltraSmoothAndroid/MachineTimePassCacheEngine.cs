
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using StardewValley;
using SObject = StardewValley.Object;

namespace UltraSmoothAndroid;

internal static class MachineTimePassCacheEngine
{
    private readonly struct CacheKey : IEquatable<CacheKey>
    {
        public readonly GameLocation Location;
        public readonly string MachineId;
        public readonly bool Spring;
        public readonly bool Summer;
        public readonly bool Fall;
        public readonly bool Winter;
        public readonly bool Raining;
        public readonly bool Outdoors;

        public CacheKey(
            GameLocation location,
            string machineId,
            bool spring,
            bool summer,
            bool fall,
            bool winter,
            bool raining,
            bool outdoors)
        {
            Location = location;
            MachineId = machineId;
            Spring = spring;
            Summer = summer;
            Fall = fall;
            Winter = winter;
            Raining = raining;
            Outdoors = outdoors;
        }

        public bool Equals(CacheKey other)
        {
            return ReferenceEquals(Location, other.Location)
                && StringComparer.Ordinal.Equals(MachineId, other.MachineId)
                && Spring == other.Spring
                && Summer == other.Summer
                && Fall == other.Fall
                && Winter == other.Winter
                && Raining == other.Raining
                && Outdoors == other.Outdoors;
        }

        public override bool Equals(object? obj)
        {
            return obj is CacheKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = RuntimeHelpers.GetHashCode(Location);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(MachineId);
                hash = (hash * 397) ^ Spring.GetHashCode();
                hash = (hash * 397) ^ Summer.GetHashCode();
                hash = (hash * 397) ^ Fall.GetHashCode();
                hash = (hash * 397) ^ Winter.GetHashCode();
                hash = (hash * 397) ^ Raining.GetHashCode();
                hash = (hash * 397) ^ Outdoors.GetHashCode();
                return hash;
            }
        }
    }

    private static readonly Dictionary<CacheKey, bool> Cache = new();

    public static bool Prefix(
        SObject __instance,
        ref bool __result,
        out CacheKey __state)
    {
        __state = default;

        GameLocation? location = __instance.Location;

        if (location == null)
            return true;

        CacheKey key = CreateKey(__instance, location);
        __state = key;

        if (Cache.TryGetValue(key, out bool result))
        {
            __result = result;
            return false;
        }

        return true;
    }

    public static void Postfix(
        bool __result,
        CacheKey __state)
    {
        if (__state.Location == null)
            return;

        Cache[__state] = __result;
    }

    private static CacheKey CreateKey(
        SObject machine,
        GameLocation location)
    {
        return new CacheKey(
            location,
            machine.QualifiedItemId,
            location.IsSpringHere(),
            location.IsSummerHere(),
            location.IsFallHere(),
            location.IsWinterHere(),
            location.IsRainingHere(),
            location.IsOutdoors
        );
    }

    public static void Clear()
    {
        Cache.Clear();
    }
}
