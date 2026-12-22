
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;

namespace UltraSmoothAndroid;

/// <summary>
/// Rendering-only culling for farm buildings.
/// Building updates and gameplay logic remain untouched.
/// </summary>
internal static class FarmBuildingRenderOptimizationEngine
{
    private static bool Enabled;
    private static int Margin = 256;

    internal static void Configure(bool enabled, int margin)
    {
        Enabled = enabled;
        Margin = System.Math.Clamp(margin, 128, 768);
    }

    internal static bool BuildingDrawPrefix(Building __instance)
    {
        if (!Enabled)
            return true;

        if (Game1.currentLocation is not Farm)
            return true;

        // Jangan culling bangunan yang sedang bergerak
        // atau masih dalam proses pembangunan.
        if (__instance.isMoving
            || (int)__instance.daysOfConstructionLeft > 0
            || (int)__instance.newConstructionTimer > 0)
        {
            return true;
        }

        int halfExtent = System.Math.Max(
            (int)__instance.tilesWide,
            (int)__instance.tilesHigh
        ) * 64 / 2;

        int effectiveMargin = Margin + halfExtent;

        Vector2 centerTile = new Vector2(
            (int)__instance.tileX + (int)__instance.tilesWide / 2f,
            (int)__instance.tileY + (int)__instance.tilesHigh / 2f
        );

        return Utility.isOnScreen(
            centerTile,
            effectiveMargin,
            Game1.currentLocation
        );
    }
}
