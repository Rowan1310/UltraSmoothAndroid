
using StardewValley;

namespace UltraSmoothAndroid;

internal static class FarmRenderOptimizationEngine
{
    private static bool Enabled;
    private static int Margin = 192;

    internal static void Configure(bool enabled, int margin)
    {
        Enabled = enabled;
        Margin = System.Math.Clamp(margin, 64, 512);
    }

    internal static bool FarmAnimalDrawPrefix(FarmAnimal __instance)
    {
        if (!Enabled)
            return true;

        if (Game1.currentLocation is not Farm)
            return true;

        return Utility.isOnScreen(
            __instance.getTileLocationPoint(),
            Margin,
            Game1.currentLocation
        );
    }
}
