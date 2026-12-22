
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;

namespace UltraSmoothAndroid;

internal static class FarmAnimalUpdateOptimizationEngine
{
    private static bool Enabled = true;

    internal static void Configure(bool enabled)
    {
        Enabled = enabled;
    }

    private static bool ShouldRun(FarmAnimal animal)
    {
        if (!Enabled)
            return true;

        Building? home = animal.home;

        // Hewan tanpa kandang tetap menggunakan update vanilla.
        if (home == null)
            return true;

        // Hanya kandang yang berada di Farm.
        if (home.GetParentLocation() is not Farm)
            return true;

        GameLocation? playerLocation = Game1.player?.currentLocation;

        if (playerLocation == null)
            return true;

        // Pastikan player masih berada di area Farm.
        bool playerOnFarm =
            playerLocation is Farm ||
            playerLocation is FarmHouse ||
            playerLocation.ParentBuilding?.GetParentLocation() is Farm;

        // Di luar Farm: jalankan vanilla.
        if (!playerOnFarm)
            return true;

        // PRIORITAS PINTU:
        // Pintu terbuka = update selalu aktif.
        if (home.animalDoorOpen.Value)
            return true;

        // PRIORITAS PLAYER:
        // Pintu tertutup = aktif hanya di kandang hewan tersebut.
        if (playerLocation == home.GetIndoors())
            return true;

        // Pintu tertutup dan player di luar kandang.
        return false;
    }

    internal static bool PrefixCurrentLocation(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (ShouldRun(__instance))
            return true;

        __result = false;
        return false;
    }

    internal static bool PrefixNotCurrentLocation(
        FarmAnimal __instance)
    {
        return ShouldRun(__instance);
    }

    internal static bool PrefixTenMinuteUpdate(
        FarmAnimal __instance)
    {
        return ShouldRun(__instance);
    }

    // AI dan perilaku internal hewan.
    internal static bool PrefixBehaviors(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (ShouldRun(__instance))
            return true;

        __result = false;
        return false;
    }
}
