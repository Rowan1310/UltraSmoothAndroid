
using System;
using System.Diagnostics;
using System.Threading;
using HarmonyLib;
using StardewValley;
using Microsoft.Xna.Framework;

namespace UltraSmoothAndroid;

internal static class MachineUpdateProfiler
{
    private sealed class Metric
    {
        public long Calls;
        public long TotalTicks;
        public long MaxTicks;
    }

    private static readonly Metric LocationUpdate = new();
    private static readonly Metric ObjectUpdate = new();
    private static readonly Metric ObjectTimeUpdate = new();

    private static long GetTimestamp()
    {
        return Stopwatch.GetTimestamp();
    }

    private static void Record(Metric metric, long start)
    {
        long elapsed = Math.Max(0, GetTimestamp() - start);

        Interlocked.Increment(ref metric.Calls);
        Interlocked.Add(ref metric.TotalTicks, elapsed);

        long currentMax;

        do
        {
            currentMax = Interlocked.Read(ref metric.MaxTicks);

            if (elapsed <= currentMax)
                break;

        } while (
            Interlocked.CompareExchange(
                ref metric.MaxTicks,
                elapsed,
                currentMax
            ) != currentMax
        );
    }

    private static double ToMilliseconds(long ticks)
    {
        return ticks * 1000.0 / Stopwatch.Frequency;
    }

    public static void Install(Harmony harmony, StardewModdingAPI.IMonitor monitor)
    {
        Patch(
            harmony,
            monitor,
            AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.UpdateWhenCurrentLocation),
                new[] { typeof(GameTime) }
            ),
            nameof(LocationPrefix),
            nameof(LocationPostfix),
            "GameLocation.UpdateWhenCurrentLocation"
        );

        Patch(
            harmony,
            monitor,
            AccessTools.Method(
                typeof(StardewValley.Object),
                "updateWhenCurrentLocation",
                new[] { typeof(GameTime) }
            ),
            nameof(ObjectPrefix),
            nameof(ObjectPostfix),
            "Object.updateWhenCurrentLocation"
        );

        Patch(
            harmony,
            monitor,
            AccessTools.Method(
                typeof(GameLocation),
                "passTimeForObjects",
                new[] { typeof(int) }
            ),
            nameof(ObjectTimePrefix),
            nameof(ObjectTimePostfix),
            "GameLocation.passTimeForObjects"
        );
    }

    private static void Patch(
        Harmony harmony,
        StardewModdingAPI.IMonitor monitor,
        System.Reflection.MethodBase? target,
        string prefixName,
        string postfixName,
        string label
    )
    {
        if (target == null)
        {
            monitor.Log(
                $"Profiler target not found: {label}",
                StardewModdingAPI.LogLevel.Warn
            );
            return;
        }

        try
        {
            harmony.Patch(
                target,
                prefix: new HarmonyMethod(
                    typeof(MachineUpdateProfiler),
                    prefixName
                ),
                postfix: new HarmonyMethod(
                    typeof(MachineUpdateProfiler),
                    postfixName
                )
            );

            monitor.Log(
                $"Profiler patch installed: {label}",
                StardewModdingAPI.LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"Profiler patch failed: {label}. {ex}",
                StardewModdingAPI.LogLevel.Error
            );
        }
    }

    // GameLocation.UpdateWhenCurrentLocation

    private static void LocationPrefix(out long __state)
    {
        __state = GetTimestamp();
    }

    private static void LocationPostfix(long __state)
    {
        Record(LocationUpdate, __state);
    }

    // StardewValley.Object.updateWhenCurrentLocation

    private static void ObjectPrefix(out long __state)
    {
        __state = GetTimestamp();
    }

    private static void ObjectPostfix(long __state)
    {
        Record(ObjectUpdate, __state);
    }

    // GameLocation.passTimeForObjects

    private static void ObjectTimePrefix(out long __state)
    {
        __state = GetTimestamp();
    }

    private static void ObjectTimePostfix(long __state)
    {
        Record(ObjectTimeUpdate, __state);
    }

    public static void LogAndReset(StardewModdingAPI.IMonitor monitor)
    {
        LogMetric(
            monitor,
            "LocationUpdate",
            LocationUpdate
        );

        LogMetric(
            monitor,
            "ObjectUpdate",
            ObjectUpdate
        );

        LogMetric(
            monitor,
            "ObjectTimeUpdate",
            ObjectTimeUpdate
        );
    }

    private static void LogMetric(
        StardewModdingAPI.IMonitor monitor,
        string name,
        Metric metric
    )
    {
        long calls = Interlocked.Exchange(ref metric.Calls, 0);
        long total = Interlocked.Exchange(ref metric.TotalTicks, 0);
        long max = Interlocked.Exchange(ref metric.MaxTicks, 0);

        double totalMs = ToMilliseconds(total);
        double maxMs = ToMilliseconds(max);
        double averageMs = calls > 0 ? totalMs / calls : 0;

        monitor.Log(
            $"[MachineProfiler] {name}: " +
            $"Calls={calls}, " +
            $"Total={totalMs:F2}ms, " +
            $"Average={averageMs:F4}ms, " +
            $"Max={maxMs:F3}ms",
            StardewModdingAPI.LogLevel.Info
        );
    }
}
