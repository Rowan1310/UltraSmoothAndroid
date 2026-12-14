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

        ContextTagCacheEngine.Configure(
            Config.EnableContextTagCache,
            Config.MaxCacheEntries
        );

        InstallContextTagCachePatch();

        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            ContextTagCacheEngine.Clear();

            Monitor.Log(
                "Context tag cache cleared after save loaded.",
                LogLevel.Trace
            );
        };

        helper.Events.GameLoop.ReturnedToTitle += (_, _) =>
        {
            ContextTagCacheEngine.Clear();
        };

        helper.Events.GameLoop.DayEnding += (_, _) =>
        {
            var stats = ContextTagCacheEngine.GetStatistics();

            Monitor.Log(
                $"ContextTagCache statistics: " +
                $"Hits={stats.Hits}, " +
                $"Misses={stats.Misses}, " +
                $"Entries={stats.Entries}",
                LogLevel.Info
            );

            ContextTagCacheEngine.Clear();
        };

        Monitor.Log(
            $"UltraSmooth Android initialized. " +
            $"ContextTagCache: " +
            $"{(Config.EnableContextTagCache ? "Enabled" : "Disabled")}. " +
            $"Maximum entries: {Config.MaxCacheEntries}.",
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
                    "ItemContextTagManager was not found. " +
                    "ContextTagCache will not be installed.",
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
                    "DoAllTagsMatch method was not found. " +
                    "ContextTagCache will not be installed.",
                    LogLevel.Warn
                );

                return;
            }

            HarmonyInstance = new Harmony(
                ModManifest.UniqueID
            );

            HarmonyInstance.Patch(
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
                "ContextTagCache patch installed successfully.",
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
}