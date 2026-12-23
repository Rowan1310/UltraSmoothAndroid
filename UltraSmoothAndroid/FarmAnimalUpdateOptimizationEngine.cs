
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

        if (home.GetParentLocation() is not Farm)
            return false;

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

        if (!playerOnFarm)
            return false;

        if (home.animalDoorOpen.Value)
            return false;

        if (playerLocation == home.GetIndoors())
            return false;

        return true;
    }

    private static void ForceSleep(FarmAnimal animal)
    {
        animal.Halt();
        animal.Sprite.StopAnimation();

        animal.isSwimming.Value = false;
        animal.hopOffset = Vector2.Zero;
        animal.uniqueFrameAccumulator = -1;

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

    internal static bool PrefixPerTenMinutes(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }

    internal static bool PrefixRandomMovements(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }

    internal static bool PrefixMovePosition(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }

    internal static bool PrefixHandleCollision(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);

        // Menandakan collision sudah ditangani.
        __result = true;
        return false;
    }

    internal static bool PrefixHandleHop(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }

    internal static bool PrefixGetNewFollowPosition(
        FarmAnimal __instance)
    {
        if (!ShouldForceSleep(__instance))
            return true;

        ForceSleep(__instance);
        return false;
    }
}
