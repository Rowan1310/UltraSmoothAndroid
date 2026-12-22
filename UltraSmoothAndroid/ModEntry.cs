
using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;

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

        FarmBuildingRenderOptimizationEngine.Configure(
            Config.EnableFarmBuildingOffscreenCulling,
            Config.FarmBuildingCullingMargin
        );

        FarmAnimalUpdateOptimizationEngine.Configure(
            Config.EnableFarmAnimalUpdateOptimization
        );

        FarmCameraSmoothingEngine.Configure(
            Config.EnableFarmCameraSmoothing,
            Config.FarmCameraSmoothingSpeed
        );

        HarmonyInstance = new Harmony(ModManifest.UniqueID);

        InstallContextTagCachePatch();
        InstallMachineDataCachePatch();
        InstallMachineTimePassCachePatch();
        InstallFarmAnimalRenderPatch();
        InstallFarmBuildingRenderPatch();
        InstallFarmAnimalSleepPatch();
        InstallFarmCameraSmoothingPatch();

        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            ClearAllCaches();
            FarmCameraSmoothingEngine.Reset();

            Monitor.Log(
                "UltraSmooth caches cleared after save loaded.",
                LogLevel.Trace
            );
        };

        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            ClearAllCaches();
            FarmCameraSmoothingEngine.Reset();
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

            ContextTagCacheEngine.Clear();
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
            $"AnimalCullingMargin: {Config.FarmAnimalCullingMargin}px. " +
            $"FarmBuildingOffscreenCulling: {Config.EnableFarmBuildingOffscreenCulling}. " +
            $"BuildingCullingMargin: {Config.FarmBuildingCullingMargin}px. " +
            $"FarmAnimalSleepOptimization: {Config.EnableFarmAnimalUpdateOptimization}. " +
            $"FarmCameraSmoothing: {Config.EnableFarmCameraSmoothing}. " +
            $"CameraSmoothingSpeed: {Config.FarmCameraSmoothingSpeed}.",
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

    private void InstallFarmBuildingRenderPatch()
    {
        try
        {
            var targetMethod = AccessTools.Method(
                typeof(Building),
                "draw",
                new[] { typeof(SpriteBatch) }
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "Building.draw(SpriteBatch) was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(FarmBuildingRenderOptimizationEngine),
                    nameof(FarmBuildingRenderOptimizationEngine.BuildingDrawPrefix)
                )
            );

            Monitor.Log(
                "Farm building off-screen culling installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Farm building rendering optimization failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmAnimalSleepPatch()
    {
        if (!Config.EnableFarmAnimalUpdateOptimization)
        {
            Monitor.Log(
                "Farm animal sleep optimization is disabled.",
                LogLevel.Info
            );
            return;
        }

        try
        {
            var currentMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updateWhenCurrentLocation"
            );

            if (currentMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.updateWhenCurrentLocation was not found.",
                    LogLevel.Warn
                );
            }
            else
            {
                HarmonyInstance!.Patch(
                    currentMethod,
                    prefix: new HarmonyMethod(
                        typeof(FarmAnimalUpdateOptimizationEngine),
                        nameof(FarmAnimalUpdateOptimizationEngine.PrefixCurrentLocation)
                    )
                );

                Monitor.Log(
                    "Farm animal current-location sleep patch installed.",
                    LogLevel.Info
                );
            }

            var notCurrentMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updateWhenNotCurrentLocation"
            );

            if (notCurrentMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.updateWhenNotCurrentLocation was not found.",
                    LogLevel.Warn
                );
            }
            else
            {
                HarmonyInstance!.Patch(
                    notCurrentMethod,
                    prefix: new HarmonyMethod(
                        typeof(FarmAnimalUpdateOptimizationEngine),
                        nameof(FarmAnimalUpdateOptimizationEngine.PrefixNotCurrentLocation)
                    )
                );

                Monitor.Log(
                    "Farm animal non-current-location sleep patch installed.",
                    LogLevel.Info
                );
            }

            var behaviorsMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "behaviors"
            );

            if (behaviorsMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.behaviors was not found.",
                    LogLevel.Warn
                );
            }
            else
            {
                HarmonyInstance!.Patch(
                    behaviorsMethod,
                    prefix: new HarmonyMethod(
                        typeof(FarmAnimalUpdateOptimizationEngine),
                        nameof(FarmAnimalUpdateOptimizationEngine.PrefixBehaviors)
                    )
                );

                Monitor.Log(
                    "Farm animal behavior sleep patch installed.",
                    LogLevel.Info
                );
            }
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Farm animal sleep optimization failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmCameraSmoothingPatch()
    {
        if (!Config.EnableFarmCameraSmoothing)
        {
            Monitor.Log(
                "Farm camera smoothing is disabled.",
                LogLevel.Info
            );
            return;
        }

        try
        {
            var targetMethod = AccessTools.Method(
                typeof(Game1),
                "UpdateViewPort",
                new[]
                {
                    typeof(bool),
                    typeof(Point)
                }
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    "Game1.UpdateViewPort(bool, Point) was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(FarmCameraSmoothingEngine),
                    nameof(FarmCameraSmoothingEngine.Prefix)
                ),
                postfix: new HarmonyMethod(
                    typeof(FarmCameraSmoothingEngine),
                    nameof(FarmCameraSmoothingEngine.Postfix)
                )
            );

            Monitor.Log(
                "Independent Farm camera smoothing installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Farm camera smoothing installation failed: {ex}",
                LogLevel.Error
            );
        }
    }
}
