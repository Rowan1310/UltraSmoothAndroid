
using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;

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

        FarmAnimalUpdateOptimizationEngine.Configure(
            Config.EnableFarmAnimalUpdateOptimization
        );

        HarmonyInstance = new Harmony(ModManifest.UniqueID);

        InstallContextTagCachePatch();
        InstallMachineDataCachePatch();
        InstallMachineTimePassCachePatch();
        InstallFarmAnimalRenderPatch();
        InstallFarmAnimalUpdateOptimizationPatch();

        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            ClearAllCaches();

            Monitor.Log(
                "UltraSmooth caches cleared after save loaded.",
                LogLevel.Trace
            );
        };

        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            ClearAllCaches();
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
            $"CullingMargin: {Config.FarmAnimalCullingMargin}px. " +
            $"FarmAnimalUpdateOptimization: {Config.EnableFarmAnimalUpdateOptimization}.",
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

    private void InstallFarmAnimalUpdateOptimizationPatch()
    {
        if (!Config.EnableFarmAnimalUpdateOptimization)
            return;

        try
        {
            // ==========================================
            // 1. UPDATE CURRENT LOCATION
            // ==========================================
            var currentMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updateWhenCurrentLocation",
                new[]
                {
                    typeof(GameTime),
                    typeof(GameLocation)
                }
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
                    "FarmAnimal current-location update patch installed.",
                    LogLevel.Info
                );
            }

            // ==========================================
            // 2. UPDATE NOT CURRENT LOCATION
            // ==========================================
            var notCurrentMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updateWhenNotCurrentLocation",
                new[]
                {
                    typeof(Building),
                    typeof(GameTime),
                    typeof(GameLocation)
                }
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
                    "FarmAnimal non-current-location update patch installed.",
                    LogLevel.Info
                );
            }

            // ==========================================
            // 3. UPDATE PER TEN MINUTES
            // ==========================================
            var tenMinuteMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "updatePerTenMinutes",
                new[]
                {
                    typeof(int),
                    typeof(GameLocation)
                }
            );

            if (tenMinuteMethod == null)
            {
                Monitor.Log(
                    "FarmAnimal.updatePerTenMinutes was not found.",
                    LogLevel.Warn
                );
            }
            else
            {
                HarmonyInstance!.Patch(
                    tenMinuteMethod,
                    prefix: new HarmonyMethod(
                        typeof(FarmAnimalUpdateOptimizationEngine),
                        nameof(FarmAnimalUpdateOptimizationEngine.PrefixTenMinuteUpdate)
                    )
                );

                Monitor.Log(
                    "FarmAnimal ten-minute update patch installed.",
                    LogLevel.Info
                );
            }

            // ==========================================
            // 4. ANIMAL BEHAVIORS / AI
            // ==========================================
            var behaviorsMethod = AccessTools.Method(
                typeof(FarmAnimal),
                "behaviors",
                new[]
                {
                    typeof(GameTime),
                    typeof(GameLocation)
                }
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
                    "FarmAnimal behaviors optimization patch installed.",
                    LogLevel.Info
                );
            }
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Farm animal update optimization failed: {ex}",
                LogLevel.Error
            );
        }
    }
}
