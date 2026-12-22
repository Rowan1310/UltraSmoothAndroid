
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

        // Optimasi hanya berlaku untuk kandang yang berada di Farm.
        if (home.GetParentLocation() is not Farm)
            return true;

        GameLocation? playerLocation = Game1.player?.currentLocation;

        if (playerLocation == null)
            return true;

        // Farm, FarmHouse, dan interior bangunan di Farm.
        bool playerOnFarm =
            playerLocation is Farm ||
            playerLocation is FarmHouse ||
            playerLocation.ParentBuilding?.GetParentLocation() is Farm;

        // Di luar area Farm: jangan membatasi update vanilla.
        if (!playerOnFarm)
            return true;

        // PRIORITAS PINTU:
        // Jika pintu terbuka, update selalu berjalan.
        if (home.animalDoorOpen.Value)
            return true;

        // PRIORITAS PLAYER:
        // Jika pintu tertutup, update hanya berjalan
        // ketika player berada di dalam kandang hewan tersebut.
        if (playerLocation == home.GetIndoors())
            return true;

        // Pintu tertutup dan player di luar kandang.
        return false;
    }

    // Hewan berada di lokasi aktif.
    internal static bool PrefixCurrentLocation(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (ShouldRun(__instance))
            return true;

        __result = false;
        return false;
    }

    // Hewan berada di lokasi nonaktif.
    internal static bool PrefixNotCurrentLocation(
        FarmAnimal __instance)
    {
        return ShouldRun(__instance);
    }

    // Update setiap sepuluh menit waktu game.
    // Menggunakan aturan yang sama persis.
    internal static bool PrefixTenMinuteUpdate(
        FarmAnimal __instance)
    {
        return ShouldRun(__instance);
    }
}
