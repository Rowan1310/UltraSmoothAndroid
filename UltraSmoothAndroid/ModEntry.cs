
using System;
using System.Collections.Generic;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace UltraSmoothAndroid;

public class ModEntry : Mod
{
    private Harmony? HarmonyInstance;
    private ModConfig Config = new();

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();

        // Configure ContextTagCache.
        ContextTagCacheEngine.Configure(
            Config.EnableContextTagCache,
            Config.MaxCacheEntries
        );

        HarmonyInstance = new Harmony(ModManifest.UniqueID);

        // Install cache patches.
        InstallContextTagCachePatch();
        InstallMachineDataCachePatch();

        // Clear caches after loading a save.
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            ContextTagCacheEngine.Clear();
            MachineDataCacheEngine.Clear();

            Monitor.Log(
                "ContextTagCache and MachineDataCache cleared after save loaded.",
                LogLevel.Trace
            );
        };

        // Clear caches when returning to title.
        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            ContextTagCacheEngine.Clear();
            MachineDataCacheEngine.Clear();
        };

        // Log ContextTagCache statistics at the end of each day.
        helper.Events.GameLoop.DayEnding += (_, _) =>
        {
            var stats = ContextTagCacheEngine.GetStatistics();

            Monitor.Log(
                "ContextTagCache statistics: " +
                $"Hits={stats.Hits}, " +
                $"Misses={stats.Misses}, " +
                $"Entries={stats.Entries}",
                LogLevel.Info
            );

            ContextTagCacheEngine.Clear();
        };

        // Clear MachineDataCache when machine data is invalidated.
        helper.Events.Content.AssetsInvalidated += (_, e) =>
        {
            foreach (var name in e.NamesWithoutLocale)
            {
                if (name.IsEquivalentTo("Data/Machines"))
                {
                    MachineDataCacheEngine.Clear();

                    Monitor.Log(
                        "MachineDataCache cleared after Data/Machines invalidation.",
                        LogLevel.Trace
                    );

                    break;
                }
            }
        };

        Monitor.Log(
            "UltraSmooth Android initialized. " +
            $"ContextTagCache: {Config.EnableContextTagCache}. " +
            "MachineDataCache: enabled.",
            LogLevel.Info
        );
    }

    private void InstallContextTagCachePatch()
    {
        try
        {
            Type? managerType = typeof(Item).Assembly.GetType(
                "StardewValley.ItemContextTagManager"
            );

            if (managerType == null)
            {
                Monitor.Log(
                    "ItemContextTagManager was not found.",
                    LogLevel.Warn
                );
                return;
            }

            var targetMethod = AccessTools.Method(
                managerType,
                "DoAllTagsMatch",
                new Type[]
                {
                    typeof(IList<string>),
                    typeof(HashSet<string>)
                }
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "DoAllTagsMatch method was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(ContextTagCacheEngine),
                    nameof(ContextTagCacheEngine.Prefix)
                ),
                postfix: new HarmonyMethod(
                    typeof(ContextTagCacheEngine),
                    nameof(ContextTagCacheEngine.Postfix)
                )
            );

            Monitor.Log(
                "Optimized ContextTagCache patch installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Failed to install ContextTagCache: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallMachineDataCachePatch()
    {
        try
        {
            var targetMethod = AccessTools.Method(
                typeof(StardewValley.Object),
                "GetMachineData"
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "Object.GetMachineData method was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(MachineDataCacheEngine),
                    nameof(MachineDataCacheEngine.Prefix)
                ),
                postfix: new HarmonyMethod(
                    typeof(MachineDataCacheEngine),
                    nameof(MachineDataCacheEngine.Postfix)
                )
            );

            Monitor.Log(
                "MachineData lookup cache patch installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Failed to install MachineDataCache: {ex}",
                LogLevel.Error
            );
        }
    }
}
