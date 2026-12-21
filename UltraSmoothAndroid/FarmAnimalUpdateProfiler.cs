
using System.Diagnostics;
using System.Threading;

namespace UltraSmoothAndroid;

/// <summary>
/// Measures the cost of FarmAnimal updates outside the current location.
/// Diagnostic only: does not skip or modify vanilla animal logic.
/// </summary>
internal static class FarmAnimalUpdateProfiler
{
    private static bool Enabled = true;

    private static long Calls;
    private static long TotalTicks;
    private static long MaxTicks;

    internal static void Configure(bool enabled)
    {
        Enabled = enabled;
        Clear();
    }

    internal static bool Prefix(out long __state)
    {
        __state = 0;

        if (!Enabled)
            return true;

        __state = Stopwatch.GetTimestamp();
        return true;
    }

    internal static void Postfix(long __state)
    {
        if (!Enabled || __state == 0)
            return;

        long elapsed = Stopwatch.GetTimestamp() - __state;

        Interlocked.Increment(ref Calls);
        Interlocked.Add(ref TotalTicks, elapsed);

        long currentMax;

        do
        {
            currentMax = Interlocked.Read(ref MaxTicks);

            if (elapsed <= currentMax)
                break;

        } while (
            Interlocked.CompareExchange(
                ref MaxTicks,
                elapsed,
                currentMax
            ) != currentMax
        );
    }

    internal static (long Calls, long TotalTicks, long MaxTicks)
        GetStatistics()
    {
        return (
            Interlocked.Read(ref Calls),
            Interlocked.Read(ref TotalTicks),
            Interlocked.Read(ref MaxTicks)
        );
    }

    internal static void Clear()
    {
        Interlocked.Exchange(ref Calls, 0);
        Interlocked.Exchange(ref TotalTicks, 0);
        Interlocked.Exchange(ref MaxTicks, 0);
    }

    internal static double ToMilliseconds(long ticks)
    {
        return ticks * 1000.0 / Stopwatch.Frequency;
    }
}
