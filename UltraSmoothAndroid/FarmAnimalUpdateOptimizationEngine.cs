
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using Microsoft.Xna.Framework;

namespace UltraSmoothAndroid;

internal static class FarmAnimalUpdateOptimizationEngine
{
    private static bool Enabled = true;

    internal static void Configure(bool enabled)
    {
        Enabled = enabled;
    }

    private static bool ShouldForceSleep(FarmAnimal animal)
    {
        if (!Enabled)
            return false;

        Building? home = animal.home;

        if (home == null)
            return false;

        // Hanya kandang yang berada di Farm.
        if (home.GetParentLocation() is not Farm)
            return false;

        // Jangan membekukan animal yang sedang berada di luar kandang.
        if (!animal.IsHome)
            return false;

        GameLocation? playerLocation =
            Game1.player?.currentLocation;

        if (playerLocation == null)
            return false;

        bool playerOnFarm =
            playerLocation is Farm ||
            playerLocation is FarmHouse ||
            playerLocation.ParentBuilding?.GetParentLocation() is Farm;

        // Di luar area Farm: vanilla tetap berjalan.
        if (!playerOnFarm)
            return false;

        // PRIORITAS PINTU:
        // Pintu terbuka = update normal.
        if (home.animalDoorOpen.Value)
            return false;

        // PRIORITAS PLAYER:
        // Pintu tertutup dan player berada di dalam
        // kandang animal ini = update normal.
        if (playerLocation == home.GetIndoors())
            return false;

        // Pintu tertutup dan player berada di luar kandang.
        return true;
    }

    private static void ForceSleep(FarmAnimal animal)
    {
        // Hentikan gerakan.
        animal.Halt();

        // Hentikan animasi berjalan.
        animal.Sprite.StopAnimation();

        // Bersihkan gerakan khusus.
        animal.isSwimming.Value = false;
        animal.hopOffset = Vector2.Zero;
        animal.uniqueFrameAccumulator = -1;

        // Gunakan frame tidur bawaan Stardew Valley.
        animal.Sprite.currentFrame =
            animal.buildingTypeILiveIn.Value.Contains("Coop")
                ? 16
                : 12;

        animal.FacingDirection = 2;
        animal.Sprite.UpdateSourceRect();
    }

    internal static bool PrefixCurrentLocation(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);

        __result = false;
        return false;
    }

    internal static bool PrefixNotCurrentLocation(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }

    internal static bool PrefixBehaviors(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);

        __result = false;
        return false;
    }
}
