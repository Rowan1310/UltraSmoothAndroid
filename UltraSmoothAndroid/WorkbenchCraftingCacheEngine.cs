
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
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
    private static IMonitor? _monitor;

    private static int _drawCalls;
    private static int _contentsCalls;
    private static int _cacheHits;
    private static int _bypasses;
    private static int _snapshotCount;
    private static int _lastContainerCount;
    private static int _lastItemCount;

    private static bool _firstDrawLogged;
    private static bool _fieldWarningLogged;
    private static bool _snapshotErrorLogged;

    public static void Configure(IMonitor monitor)
    {
        _monitor = monitor;
    }

    public static void DrawPrefix(CraftingPage __instance)
    {
        _drawCalls++;

        ClearActiveCache();

        if (MaterialContainersField == null)
        {
            if (!_fieldWarningLogged)
            {
                _fieldWarningLogged = true;

                _monitor?.Log(
                    "DIAGNOSTIC: CraftingPage._materialContainers field was not found.",
                    LogLevel.Warn
                );
            }

            LogStatisticsIfNeeded();
            return;
        }

        try
        {
            object? rawContainers =
                MaterialContainersField.GetValue(__instance);

            if (rawContainers is not IEnumerable<IInventory> containers)
            {
                if (!_fieldWarningLogged)
                {
                    _fieldWarningLogged = true;

                    _monitor?.Log(
                        "DIAGNOSTIC: _materialContainers exists, but its runtime value " +
                        $"is not IEnumerable<IInventory>. Runtime type: " +
                        $"{rawContainers?.GetType().FullName ?? "null"}",
                        LogLevel.Warn
                    );
                }

                LogStatisticsIfNeeded();
                return;
            }

            var snapshot = new List<Item>();
            int containerCount = 0;

            foreach (IInventory container in containers)
            {
                if (container == null)
                    continue;

                containerCount++;
                snapshot.AddRange(container);
            }

            _activePage = __instance;
            _cachedContents = snapshot;

            _snapshotCount++;
            _lastContainerCount = containerCount;
            _lastItemCount = snapshot.Count;

            if (!_firstDrawLogged)
            {
                _firstDrawLogged = true;

                _monitor?.Log(
                    "DIAGNOSTIC: Workbench draw reached. " +
                    $"FieldType={MaterialContainersField.FieldType.FullName}. " +
                    $"RuntimeType={rawContainers.GetType().FullName}. " +
                    $"Containers={containerCount}. " +
                    $"Items={snapshot.Count}.",
                    LogLevel.Info
                );
            }
        }
        catch (Exception ex)
        {
            ClearActiveCache();

            if (!_snapshotErrorLogged)
            {
                _snapshotErrorLogged = true;

                _monitor?.Log(
                    $"DIAGNOSTIC: Failed to create inventory snapshot: {ex}",
                    LogLevel.Error
                );
            }
        }

        LogStatisticsIfNeeded();
    }

    public static void DrawPostfix(CraftingPage __instance)
    {
        if (ReferenceEquals(_activePage, __instance))
            ClearActiveCache();
    }

    public static Exception? DrawFinalizer(
        CraftingPage __instance,
        Exception? __exception)
    {
        if (ReferenceEquals(_activePage, __instance))
            ClearActiveCache();

        return __exception;
    }

    public static bool GetContainerContentsPrefix(
        CraftingPage __instance,
        ref IList<Item>? __result)
    {
        _contentsCalls++;

        if (ReferenceEquals(_activePage, __instance) &&
            _cachedContents != null)
        {
            _cacheHits++;
            __result = _cachedContents;

            return false;
        }

        _bypasses++;
        return true;
    }

    private static void ClearActiveCache()
    {
        _activePage = null;
        _cachedContents = null;
    }

    private static void LogStatisticsIfNeeded()
    {
        if (_drawCalls == 0 || _drawCalls % 300 != 0)
            return;

        _monitor?.Log(
            "Workbench cache diagnostics: " +
            $"DrawCalls={_drawCalls}, " +
            $"ContentsCalls={_contentsCalls}, " +
            $"CacheHits={_cacheHits}, " +
            $"Bypasses={_bypasses}, " +
            $"Snapshots={_snapshotCount}, " +
            $"LastContainers={_lastContainerCount}, " +
            $"LastItems={_lastItemCount}.",
            LogLevel.Info
        );
    }
}
