
using System.Diagnostics;
using System.Threading;
using StardewModdingAPI;

namespace UltraSmoothAndroid;

internal enum CullingCategory
{
    Object,
    Crop,
    TerrainFeature,
    LargeClutter
}

internal static class CullingDiagnosticsEngine
{
    private const double LogIntervalSeconds = 5d;

    private static IMonitor? Monitor;
    private static long NextLogAt;

    private static long ObjectChecked;
    private static long ObjectCulled;

    private static long CropChecked;
    private static long CropCulled;

    private static long TerrainFeatureChecked;
    private static long TerrainFeatureCulled;

    private static long LargeClutterChecked;
    private static long LargeClutterCulled;

    public static void Configure(IMonitor monitor)
    {
        Monitor = monitor;

        if (Interlocked.Read(ref NextLogAt) == 0)
        {
            Interlocked.Exchange(
                ref NextLogAt,
                Stopwatch.GetTimestamp()
                + (long)(LogIntervalSeconds * Stopwatch.Frequency)
            );
        }
    }

    public static void Record(
        CullingCategory category,
        bool visible)
    {
        switch (category)
        {
            case CullingCategory.Object:
                Interlocked.Increment(ref ObjectChecked);

                if (!visible)
                    Interlocked.Increment(ref ObjectCulled);

                break;

            case CullingCategory.Crop:
                Interlocked.Increment(ref CropChecked);

                if (!visible)
                    Interlocked.Increment(ref CropCulled);

                break;

            case CullingCategory.TerrainFeature:
                Interlocked.Increment(ref TerrainFeatureChecked);

                if (!visible)
                    Interlocked.Increment(ref TerrainFeatureCulled);

                break;

            case CullingCategory.LargeClutter:
                Interlocked.Increment(ref LargeClutterChecked);

                if (!visible)
                    Interlocked.Increment(ref LargeClutterCulled);

                break;
        }

        TryLog();
    }

    private static void TryLog()
    {
        try
        {
            IMonitor? monitor = Monitor;

            if (monitor == null)
                return;

            long now = Stopwatch.GetTimestamp();
            long next = Interlocked.Read(ref NextLogAt);

            if (now < next)
                return;

            long newNext =
                now + (long)(
                    LogIntervalSeconds * Stopwatch.Frequency
                );

            if (Interlocked.CompareExchange(
                ref NextLogAt,
                newNext,
                next
            ) != next)
            {
                return;
            }

            long objectChecked =
                Interlocked.Exchange(ref ObjectChecked, 0);

            long objectCulled =
                Interlocked.Exchange(ref ObjectCulled, 0);

            long cropChecked =
                Interlocked.Exchange(ref CropChecked, 0);

            long cropCulled =
                Interlocked.Exchange(ref CropCulled, 0);

            long terrainChecked =
                Interlocked.Exchange(ref TerrainFeatureChecked, 0);

            long terrainCulled =
                Interlocked.Exchange(ref TerrainFeatureCulled, 0);

            long clutterChecked =
                Interlocked.Exchange(ref LargeClutterChecked, 0);

            long clutterCulled =
                Interlocked.Exchange(ref LargeClutterCulled, 0);

            long totalChecked =
                objectChecked
                + cropChecked
                + terrainChecked
                + clutterChecked;

            if (totalChecked == 0)
                return;

            monitor.Log(
                "[UltraSmooth Culling Diagnostics] " +
                $"Window={LogIntervalSeconds:0}s | " +
                $"Object: Checked={objectChecked}, " +
                $"Culled={objectCulled}, " +
                $"Kept={objectChecked - objectCulled} | " +
                $"Crop: Checked={cropChecked}, " +
                $"Culled={cropCulled}, " +
                $"Kept={cropChecked - cropCulled} | " +
                $"TerrainFeature: Checked={terrainChecked}, " +
                $"Culled={terrainCulled}, " +
                $"Kept={terrainChecked - terrainCulled} | " +
                $"LargeClutter: Checked={clutterChecked}, " +
                $"Culled={clutterCulled}, " +
                $"Kept={clutterChecked - clutterCulled}",
                LogLevel.Info
            );
        }
        catch
        {
            // Diagnostics must never interrupt rendering.
        }
    }
}
