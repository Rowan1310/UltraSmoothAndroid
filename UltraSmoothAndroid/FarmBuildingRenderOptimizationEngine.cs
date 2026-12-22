
using StardewValley;
using StardewValley.Buildings;

namespace UltraSmoothAndroid;

/// <summary>
/// Rendering-only optimization for farm buildings.
/// Does not skip building updates or gameplay logic.
/// </summary>
internal static class FarmBuildingRenderOptimizationEngine
{
    private static bool Enabled;
    private static int Margin = 256;

    internal static void Configure(bool enabled, int margin)
    {
        Enabled = enabled;
        Margin = System.Math.Clamp(margin, 64, 1024);
    }

    internal static bool BuildingDrawPrefix(Building __instance)
    {
        if (!Enabled)
            return true;

        if (Game1.currentLocation is not Farm)
            return true;

        // Never cull buildings while they are moving.
        if (__instance.isMoving)
            return true;

        // Preserve normal rendering during construction.
        if (__instance.daysOfConstructionLeft > 0)
            return true;

        int width = System.Math.Max(1, __instance.tilesWide);
        int height = System.Math.Max(1, __instance.tilesHigh);

        int centerX = __instance.tileX.Value + width / 2;
        int centerY = __instance.tileY.Value + height / 2;

        int buildingMargin = Margin
            + System.Math.Max(width, height) * 64;

        return Utility.isOnScreen(
            new Microsoft.Xna.Framework.Point(centerX, centerY),
            buildingMargin,
            Game1.currentLocation
        );
    }
}
