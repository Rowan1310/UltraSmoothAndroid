
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Menus;

namespace UltraSmoothAndroid;

internal static class WorkbenchCraftingCacheEngine
{
    private const int ReportEveryDrawCalls = 120;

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
    private static long _snapshotTicksTotal;
    private static long _snapshotTicksMax;

    private static bool _firstDrawCallbackLogged;
    private static bool _firstContentsCallbackLogged;
    private static bool _fieldWarningLogged;
    private static bool _snapshotErrorLogged;

    public static void Configure(IMonitor monitor)
    {
        _monitor = monitor;
    }

    public static void DrawPrefix(CraftingPage __instance)
    {
        _drawCalls++;

        if (!_firstDrawCallbackLogged)
        {
            _firstDrawCallbackLogged = true;

            _monitor?.Log(
                "DIAGNOSTIC: CraftingPage.draw prefix is executing. " +
                $"MaterialContainersFieldFound={MaterialContainersField != null}.",
                LogLevel.Info
            );
        }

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

        long snapshotStart = Stopwatch.GetTimestamp();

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
                        "is not IEnumerable<IInventory>. Runtime type: " +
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

            if (_snapshotCount == 1)
            {
                _monitor?.Log(
                    "DIAGNOSTIC: First workbench inventory snapshot succeeded. " +
                    $"FieldType={MaterialContainersField.FieldType.FullName}. " +
                    $"RuntimeType={rawContainers.GetType().FullName}. " +
                    $"Containers={containerCount}. Items={snapshot.Count}.",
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
        finally
        {
            long elapsedTicks = Stopwatch.GetTimestamp() - snapshotStart;
            _snapshotTicksTotal += elapsedTicks;

            if (elapsedTicks > _snapshotTicksMax)
                _snapshotTicksMax = elapsedTicks;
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

        if (!_firstContentsCallbackLogged)
        {
            _firstContentsCallbackLogged = true;

            _monitor?.Log(
                "DIAGNOSTIC: CraftingPage.getContainerContents prefix is executing.",
                LogLevel.Info
            );
        }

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
        if (_drawCalls == 0 || _drawCalls % ReportEveryDrawCalls != 0)
            return;

        double totalSnapshotMs =
            _snapshotTicksTotal * 1000.0 / Stopwatch.Frequency;

        double maxSnapshotMs =
            _snapshotTicksMax * 1000.0 / Stopwatch.Frequency;

        _monitor?.Log(
            "Workbench cache diagnostics: " +
            $"DrawCalls={_drawCalls}, " +
            $"ContentsCalls={_contentsCalls}, " +
            $"CacheHits={_cacheHits}, " +
            $"Bypasses={_bypasses}, " +
            $"Snapshots={_snapshotCount}, " +
            $"LastContainers={_lastContainerCount}, " +
            $"LastItems={_lastItemCount}, " +
            $"SnapshotTotalMs={totalSnapshotMs:0.000}, " +
            $"SnapshotMaxMs={maxSnapshotMs:0.000}.",
            LogLevel.Info
        );
    }
}
