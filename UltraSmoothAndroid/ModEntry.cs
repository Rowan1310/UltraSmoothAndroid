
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

        ApplyConfig();

        HarmonyInstance = new Harmony(ModManifest.UniqueID);

        InstallContextTagCachePatch();
        InstallMachineDataCachePatch();
        InstallMachineTimePassCachePatch();

        InstallFarmAnimalRenderPatch();
        InstallFarmBuildingRenderPatch();
        InstallFarmTerrainFeatureCullingPatches();

        InstallFarmObjectCullingPatch();
        InstallFarmCropCullingPatch();

        InstallFarmAnimalSleepPatch();
        InstallFarmCameraSmoothingPatch();

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;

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
            $"FarmTerrainFeatureCulling: {Config.EnableFarmTerrainFeatureCulling}. " +
            $"TerrainFeatureMargin: {Config.FarmTerrainFeatureCullingMargin}px. " +
            $"FarmLargeClutterCulling: {Config.EnableFarmLargeClutterCulling}. " +
            $"LargeClutterMargin: {Config.FarmLargeClutterCullingMargin}px. " +
            $"FarmObjectCulling: {Config.EnableFarmObjectCulling}. " +
            $"ObjectCullingMargin: {Config.FarmObjectCullingMargin}px. " +
            $"FarmCropCulling: {Config.EnableFarmCropCulling}. " +
            $"CropCullingMargin: {Config.FarmCropCullingMargin}px. " +
            $"FarmAnimalSleepOptimization: {Config.EnableFarmAnimalUpdateOptimization}. " +
            $"FarmCameraSmoothing: {Config.EnableFarmCameraSmoothing}. " +
            $"FarmCameraSpeed: {Config.FarmCameraSmoothingSpeed}. " +
            $"OtherMapsCameraSmoothing: {Config.EnableOtherMapsCameraSmoothing}. " +
            $"OtherMapsCameraSpeed: {Config.OtherMapsCameraSmoothingSpeed}.",
            LogLevel.Info
        );
    }

    private void ApplyConfig()
    {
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

        TerrainFeatureCullingEngine.Configure(
            Config.EnableFarmTerrainFeatureCulling,
            Config.FarmTerrainFeatureCullingMargin,
            Config.EnableFarmLargeClutterCulling,
            Config.FarmLargeClutterCullingMargin
        );

        ObjectCullingEngine.Configure(
            Config.EnableFarmObjectCulling,
            Config.FarmObjectCullingMargin
        );

        CropCullingEngine.Configure(
            Config.EnableFarmCropCulling,
            Config.FarmCropCullingMargin
        );

        FarmAnimalUpdateOptimizationEngine.Configure(
            Config.EnableFarmAnimalUpdateOptimization
        );

        FarmCameraSmoothingEngine.Configure(
            Config.EnableFarmCameraSmoothing,
            Config.FarmCameraSmoothingSpeed,
            Config.EnableOtherMapsCameraSmoothing,
            Config.OtherMapsCameraSmoothingSpeed
        );
    }

    private void OnGameLaunched(object? sender, EventArgs e)
    {
        RegisterGenericModConfigMenu();
    }

    private void RegisterGenericModConfigMenu()
    {
        try
        {
            var configMenu =
                Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(
                    "spacechase0.GenericModConfigMenu"
                );

            if (configMenu is null)
            {
                Monitor.Log(
                    "GMCM not found. Configuration menu integration skipped.",
                    LogLevel.Info
                );
                return;
            }

            configMenu.Register(
                mod: ModManifest,
                reset: ResetConfig,
                save: SaveConfig
            );

            // Context Tag Cache
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Context Tag Cache"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableContextTagCache,
                value =>
                {
                    Config.EnableContextTagCache = value;
                    ApplyConfig();
                },
                () => "Enable Context Tag Cache",
                () => "Enable caching for item context tag checks."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.MaxCacheEntries,
                value =>
                {
                    Config.MaxCacheEntries = value;
                    ApplyConfig();
                },
                () => "Maximum Cache Entries",
                () => "Maximum number of cached context tag entries.",
                min: 256,
                max: 16384,
                interval: 256
            );

            // Farm Animal Rendering
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Animal Rendering"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmAnimalOffscreenCulling,
                value =>
                {
                    Config.EnableFarmAnimalOffscreenCulling = value;
                    ApplyConfig();
                },
                () => "Enable Animal Off-screen Culling",
                () => "Skip drawing farm animals outside the visible screen area."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmAnimalCullingMargin,
                value =>
                {
                    Config.FarmAnimalCullingMargin = value;
                    ApplyConfig();
                },
                () => "Animal Culling Margin",
                () => "Extra screen margin around animals before drawing is skipped.",
                min: 64,
                max: 512,
                interval: 32
            );

            // Farm Building Rendering
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Building Rendering"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmBuildingOffscreenCulling,
                value =>
                {
                    Config.EnableFarmBuildingOffscreenCulling = value;
                    ApplyConfig();
                },
                () => "Enable Building Off-screen Culling",
                () => "Skip drawing farm buildings outside the visible screen area."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmBuildingCullingMargin,
                value =>
                {
                    Config.FarmBuildingCullingMargin = value;
                    ApplyConfig();
                },
                () => "Building Culling Margin",
                () => "Extra screen margin around buildings before drawing is skipped.",
                min: 64,
                max: 1024,
                interval: 64
            );

            // Farm Terrain Feature Rendering
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Terrain Feature Rendering"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmTerrainFeatureCulling,
                value =>
                {
                    Config.EnableFarmTerrainFeatureCulling = value;
                    ApplyConfig();
                },
                () => "Enable Terrain Feature Culling",
                () => "Skip drawing off-screen farm terrain features."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmTerrainFeatureCullingMargin,
                value =>
                {
                    Config.FarmTerrainFeatureCullingMargin = value;
                    ApplyConfig();
                },
                () => "Terrain Feature Culling Margin",
                () => "Extra screen margin for ordinary terrain features.",
                min: 64,
                max: 512,
                interval: 32
            );

            // Farm Large Clutter Rendering
            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmLargeClutterCulling,
                value =>
                {
                    Config.EnableFarmLargeClutterCulling = value;
                    ApplyConfig();
                },
                () => "Enable Large Clutter Culling",
                () => "Skip drawing off-screen large terrain features and resource clumps."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmLargeClutterCullingMargin,
                value =>
                {
                    Config.FarmLargeClutterCullingMargin = value;
                    ApplyConfig();
                },
                () => "Large Clutter Culling Margin",
                () => "Extra screen margin for large terrain features and resource clumps.",
                min: 128,
                max: 768,
                interval: 32
            );

            // Farm Object Rendering
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Object Rendering"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmObjectCulling,
                value =>
                {
                    Config.EnableFarmObjectCulling = value;
                    ApplyConfig();
                },
                () => "Enable Object Culling",
                () => "Skip drawing farm objects outside the expanded viewport."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmObjectCullingMargin,
                value =>
                {
                    Config.FarmObjectCullingMargin = value;
                    ApplyConfig();
                },
                () => "Object Culling Margin",
                () => "Extra screen margin around objects before drawing is skipped.",
                min: 64,
                max: 768,
                interval: 32
            );

            // Farm Crop Rendering
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Crop Rendering"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmCropCulling,
                value =>
                {
                    Config.EnableFarmCropCulling = value;
                    ApplyConfig();
                },
                () => "Enable Crop Culling",
                () => "Skip drawing farm crops outside the expanded viewport."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmCropCullingMargin,
                value =>
                {
                    Config.FarmCropCullingMargin = value;
                    ApplyConfig();
                },
                () => "Crop Culling Margin",
                () => "Extra screen margin around crops before drawing is skipped.",
                min: 64,
                max: 512,
                interval: 32
            );

            // Farm Animal Update
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Animal Update"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmAnimalUpdateOptimization,
                value =>
                {
                    Config.EnableFarmAnimalUpdateOptimization = value;
                    ApplyConfig();
                },
                () => "Enable Animal Sleep Optimization",
                () => "Reduce animal updates according to the existing door and player-location rules."
            );

            // Farm Camera Smoothing
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Farm Camera Smoothing"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableFarmCameraSmoothing,
                value =>
                {
                    Config.EnableFarmCameraSmoothing = value;
                    ApplyConfig();
                },
                () => "Enable Farm Camera Smoothing",
                () => "Smooth camera movement on the Farm map."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.FarmCameraSmoothingSpeed,
                value =>
                {
                    Config.FarmCameraSmoothingSpeed = value;
                    ApplyConfig();
                },
                () => "Farm Camera Smoothing Speed",
                () => "Higher values make the camera follow the target faster.",
                min: 2f,
                max: 30f,
                interval: 1f,
                formatValue: value => value.ToString("0.0")
            );

            // Other Maps Camera Smoothing
            configMenu.AddSectionTitle(
                ModManifest,
                () => "Other Maps Camera Smoothing"
            );

            configMenu.AddBoolOption(
                ModManifest,
                () => Config.EnableOtherMapsCameraSmoothing,
                value =>
                {
                    Config.EnableOtherMapsCameraSmoothing = value;
                    ApplyConfig();
                },
                () => "Enable Other Maps Camera Smoothing",
                () => "Smooth camera movement on maps other than the Farm."
            );

            configMenu.AddNumberOption(
                ModManifest,
                () => Config.OtherMapsCameraSmoothingSpeed,
                value =>
                {
                    Config.OtherMapsCameraSmoothingSpeed = value;
                    ApplyConfig();
                },
                () => "Other Maps Camera Smoothing Speed",
                () => "Higher values make the camera follow the target faster.",
                min: 2f,
                max: 30f,
                interval: 1f,
                formatValue: value => value.ToString("0.0")
            );

            Monitor.Log(
                "GMCM integration registered successfully.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"GMCM registration failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void ResetConfig()
    {
        Config = new ModConfig();
        ApplyConfig();

        Monitor.Log(
            "Configuration reset to default values.",
            LogLevel.Info
        );
    }

    private void SaveConfig()
    {
        Helper.WriteConfig(Config);

        Monitor.Log(
            "Configuration saved.",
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

    private void InstallFarmTerrainFeatureCullingPatches()
    {
        try
        {
            int patchedCount =
                TerrainFeatureCullingEngine.InstallPatches(
                    HarmonyInstance!,
                    Monitor
                );

            if (patchedCount <= 0)
            {
                Monitor.Log(
                    "No TerrainFeature draw methods were patched.",
                    LogLevel.Warn
                );
            }
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"TerrainFeature culling installation failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmObjectCullingPatch()
    {
        try
        {
            int patchedCount = ObjectCullingEngine.InstallPatches(
                HarmonyInstance!,
                Monitor
            );

            if (patchedCount <= 0)
            {
                Monitor.Log(
                    "No Object draw methods were patched.",
                    LogLevel.Warn
                );
            }
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Object culling installation failed: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmCropCullingPatch()
    {
        try
        {
            int patchedCount = CropCullingEngine.InstallPatches(
                HarmonyInstance!,
                Monitor
            );

            if (patchedCount <= 0)
            {
                Monitor.Log(
                    "Crop draw method was not patched.",
                    LogLevel.Warn
                );
            }
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Crop culling installation failed: {ex}",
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

        InstallAnimalPrefix(
            "updateWhenCurrentLocation",
            new[]
            {
                typeof(GameTime),
                typeof(GameLocation)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixCurrentLocation)
        );

        InstallAnimalPrefix(
            "updateWhenNotCurrentLocation",
            new[]
            {
                typeof(Building),
                typeof(GameTime),
                typeof(GameLocation)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixNotCurrentLocation)
        );

        InstallAnimalPrefix(
            "behaviors",
            new[]
            {
                typeof(GameTime),
                typeof(GameLocation)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixBehaviors)
        );

        InstallAnimalPrefix(
            "updatePerTenMinutes",
            new[]
            {
                typeof(int),
                typeof(GameLocation)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixPerTenMinutes)
        );

        InstallAnimalPrefix(
            "UpdateRandomMovements",
            Type.EmptyTypes,
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixRandomMovements)
        );

        InstallAnimalPrefix(
            "MovePosition",
            new[]
            {
                typeof(GameTime),
                typeof(xTile.Dimensions.Rectangle),
                typeof(GameLocation)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixMovePosition)
        );

        InstallAnimalPrefix(
            "HandleCollision",
            new[]
            {
                typeof(Microsoft.Xna.Framework.Rectangle)
            },
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixHandleCollision)
        );

        InstallAnimalPrefix(
            "HandleHop",
            Type.EmptyTypes,
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixHandleHop)
        );

        InstallAnimalPrefix(
            "GetNewFollowPosition",
            Type.EmptyTypes,
            nameof(FarmAnimalUpdateOptimizationEngine.PrefixGetNewFollowPosition)
        );
    }

    private void InstallAnimalPrefix(
        string methodName,
        Type[] parameterTypes,
        string prefixName)
    {
        try
        {
            var targetMethod = AccessTools.Method(
                typeof(FarmAnimal),
                methodName,
                parameterTypes
            );

            if (targetMethod == null)
            {
                Monitor.Log(
                    $"FarmAnimal.{methodName} was not found.",
                    LogLevel.Warn
                );
                return;
            }

            HarmonyInstance!.Patch(
                targetMethod,
                prefix: new HarmonyMethod(
                    typeof(FarmAnimalUpdateOptimizationEngine),
                    prefixName
                )
            );

            Monitor.Log(
                $"FarmAnimal.{methodName} optimization installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Failed to install FarmAnimal.{methodName}: {ex}",
                LogLevel.Error
            );
        }
    }

    private void InstallFarmCameraSmoothingPatch()
    {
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
                "Farm and other maps camera smoothing patch installed.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            Monitor.Log(
                $"Camera smoothing installation failed: {ex}",
                LogLevel.Error
            );
        }
    }
}
