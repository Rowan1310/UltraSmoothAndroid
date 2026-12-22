
using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Menus;

namespace UltraSmoothAndroid;

/// <summary>
/// Reuses one material-container snapshot while CraftingPage draws its recipe grid.
/// The snapshot is discarded immediately after the draw call.
/// </summary>
internal static class WorkbenchCraftingCacheEngine
{
    private static CraftingPage? _activePage;
    private static List<Item>? _cachedContents;

    public static void DrawPrefix(CraftingPage __instance)
    {
        Clear();

        // Regular crafting has no material containers.
        // Leave vanilla behavior untouched.
        if (__instance._materialContainers is null)
            return;

        var snapshot = new List<Item>();

        foreach (IInventory container in __instance._materialContainers)
        {
            if (container is not null)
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
            _cachedContents is null)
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
