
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

        // Jangan mengubah hewan yang tidak memiliki kandang.
        if (home == null)
            return true;

        // Hanya bangunan yang berada di Farm.
        if (home.GetParentLocation() is not Farm)
            return true;

        GameLocation? playerLocation = Game1.player?.currentLocation;

        if (playerLocation == null)
            return true;

        // Pastikan pemain memang berada di area Farm,
        // termasuk interior bangunan di Farm dan FarmHouse.
        bool playerOnFarm =
            playerLocation is Farm ||
            playerLocation is FarmHouse ||
            playerLocation.ParentBuilding?.GetParentLocation() is Farm;

        if (!playerOnFarm)
            return true;

        // Prioritas pertama: pintu terbuka berarti update aktif.
        if (home.animalDoorOpen.Value)
            return true;

        // Pintu tertutup: update aktif jika pemain berada
        // di dalam kandang milik hewan tersebut.
        if (playerLocation == home.GetIndoors())
            return true;

        // Pintu tertutup dan pemain berada di luar kandang.
        return false;
    }

    internal static bool PrefixNotCurrentLocation(
        FarmAnimal __instance)
    {
        return ShouldRun(__instance);
    }

    internal static bool PrefixCurrentLocation(
        FarmAnimal __instance,
        ref bool __result)
    {
        if (ShouldRun(__instance))
            return true;

        // Metode asli mengembalikan bool.
        // Jika dilewati, hasilnya harus false.
        __result = false;

        return false;
    }
}
