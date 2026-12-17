
using System.Collections.Generic;
using HarmonyLib;
using StardewValley;
using StardewValley.GameData.Machines;
using SObject = StardewValley.Object;

namespace UltraSmoothAndroid;

internal static class MachineDataCacheEngine
{
    private static readonly Dictionary<string, MachineData?> Cache =
        new(System.StringComparer.Ordinal);

    public static bool Prefix(
        SObject __instance,
        ref MachineData __result
    )
    {
        string id = __instance.QualifiedItemId;

        if (Cache.TryGetValue(id, out MachineData? data))
        {
            __result = data!;
            return false;
        }

        return true;
    }

    public static void Postfix(
        SObject __instance,
        MachineData __result
    )
    {
        string id = __instance.QualifiedItemId;
        Cache[id] = __result;
    }

    public static void Clear()
    {
        Cache.Clear();
    }
}
