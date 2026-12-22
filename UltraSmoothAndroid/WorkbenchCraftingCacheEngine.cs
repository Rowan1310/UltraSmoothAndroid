
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Menus;

namespace UltraSmoothAndroid;

internal static class WorkbenchCraftingCacheEngine
{
    private static readonly FieldInfo? MaterialContainersField =
        AccessTools.Field(
            typeof(CraftingPage),
            "_materialContainers"
        );

    private static CraftingPage? _activePage;
    private static List<Item>? _cachedContents;

    public static void DrawPrefix(CraftingPage __instance)
    {
        Clear();

        if (MaterialContainersField == null)
            return;

        object? rawContainers =
            MaterialContainersField.GetValue(__instance);

        if (rawContainers is not IEnumerable<IInventory> containers)
            return;

        var snapshot = new List<Item>();

        foreach (IInventory container in containers)
        {
            if (container != null)
                snapshot.AddRange(container);
        }

        _activePage = __instance;
        _cachedContents = snapshot;
    }

    public static void DrawPostfix(CraftingPage __instance)
    {
        if (ReferenceEquals(_activePage, __instance))
            Clear();
    }

    public static Exception? DrawFinalizer(
        CraftingPage __instance,
        Exception? __exception)
    {
        if (ReferenceEquals(_activePage, __instance))
            Clear();

        return __exception;
    }

    public static bool GetContainerContentsPrefix(
        CraftingPage __instance,
        ref IList<Item>? __result)
    {
        if (!ReferenceEquals(_activePage, __instance) ||
            _cachedContents == null)
        {
            return true;
        }

        __result = _cachedContents;
        return false;
    }

    private static void Clear()
    {
        _activePage = null;
        _cachedContents = null;
    }
}
