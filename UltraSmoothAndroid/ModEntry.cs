
using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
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

        ContextTagCacheEngine.Configure(
            Config.EnableContextTagCache,
            Config.MaxCacheEntries
        );

        FarmRenderOptimizationEngine.Configure(
            Config.EnableFarmAnimalOffscreenCulling,
            Config.FarmAnimalCullingMargin
        );

        FarmAnimalUpdateProfiler.Configure(
            Config.EnableFarmAnimalUpdateProfiler
        );

        HarmonyInstance = new Harmony(ModManifest.UniqueID);

        InstallContextTagCachePatch();
        InstallMachineDataCachePatch();
        InstallMachineTimePassCachePatch();
        InstallFarmAnimalRenderPatch();
        InstallFarmAnimalUpdateProfilerPatch();

        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            ClearAllCaches();
            FarmAnimalUpdateProfiler.Clear();

            Monitor.Log(
                "UltraSmooth caches and animal profiler cleared after save loaded.",
                LogLevel.Trace
            );
        };

        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            ClearAllCaches();
            FarmAnimalUpdateProfiler.Clear();
        };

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

            LogFarmAnimalProfiler();

            ContextTagCacheEngine.Clear();
            FarmAnimalUpdateProfiler.Clear();
        };

        helper.Events.Content.AssetsInvalidated += (_, e) =>
        {
            foreach (var name in e.NamesWithoutLocale)
            {
                if (name.IsEquivalentTo("Data/Machines"))
                {
                    MachineDataCacheEngine.Clear();
                    MachineTimePassCacheEngine.Clear();

                    Monitor.Log(
                        "Machine caches cleared after Data/Machines invalidation.",
                        LogLevel.Trace
                    );

                    break;
                }
            }
        };

        Monitor.Log(
            "UltraSmooth Android initialized. " +
            $"ContextTagCache: {Config.EnableContextTagCache}. " +
            "MachineDataCache: enabled. " +
            "MachineTimePassCache: enabled. " +
            $"FarmAnimalOffscreenCulling: {Config.EnableFarmAnimalOffscreenCulling}. " +
            $"CullingMargin: {Config.FarmAnimalCullingMargin}px. " +
            $"FarmAnimalUpdateProfiler: {Config.EnableFarmAnimalUpdateProfiler}.",
            LogLevel.Info
        );
    }

    private void LogFarmAnimalProfiler()
    {
        if (!Config.EnableFarmAnimalUpdateProfiler)
            return;

        var stats = FarmAnimalUpdateProfiler.GetStatistics();

        double totalMs =
            FarmAnimalUpdateProfiler.ToMilliseconds(stats.TotalTicks);

        double maxMs =
            FarmAnimalUpdateProfiler.ToMilliseconds(stats.MaxTicks);

        double averageMs = stats.Calls > 0
            ? totalMs / stats.Calls
            : 0;

        Monitor.Log(
            "FarmAnimal Update Profiler: " +
            $"Calls={stats.Calls}, " +
            $"Total={totalMs:F3} ms, " +
            $"Average={averageMs:F5} ms, " +
            $"Max={maxMs:F5} ms.",
            LogLevel.Info
        );
    }

    private static void ClearAllCaches()
    {
        ContextTagCacheEngine.Clear();
        MachineDataCacheEngine.Clear();
        MachineTimePassCacheEngine.Clear();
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
                "ContextTagCache patch installed.",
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

    private void InstallMachineTimePassCachePatch()
    {
        try
        {
            var targetMethod = AccessTools.Method(
                typeof(StardewValley.Object),
                "ShouldTimePassForMachine"
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "Object.ShouldTimePassForMachine method was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(MachineTimePassCacheEngine),
                    nameof(MachineTimePassCacheEngine.Prefix)
                ),
                postfix: new HarmonyMethod(
                    typeof(MachineTimePassCacheEngine),
                    nameof(MachineTimePassCacheEngine.Postfix)
                )
            );

            Monitor.Log(
                "MachineTimePassCache patch installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Failed to install MachineTimePassCache: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmAnimalRenderPatch()
    {
        try
        {
            var targetMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "draw",
                new[] { typeof(SpriteBatch) }
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.draw was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(FarmRenderOptimizationEngine),
                    nameof(FarmRenderOptimizationEngine.FarmAnimalDrawPrefix)
                )
            );

            Monitor.Log(
                "Farm animal off-screen culling installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Farm rendering optimization failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmAnimalUpdateProfilerPatch()
    {
        if (!Config.EnableFarmAnimalUpdateProfiler)
            return;

        try
        {
            var targetMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updateWhenNotCurrentLocation"
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.updateWhenNotCurrentLocation was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(FarmAnimalUpdateProfiler),
                    nameof(FarmAnimalUpdateProfiler.Prefix)
                ),
                postfix: new HarmonyMethod(
                    typeof(FarmAnimalUpdateProfiler),
                    nameof(FarmAnimalUpdateProfiler.Postfix)
                )
            );

            Monitor.Log(
                "FarmAnimal update profiler installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"FarmAnimal update profiler failed: {ex}",
                LogLevel.Error
            );
        }
    }
}
