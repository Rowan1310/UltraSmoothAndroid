
using StardewValley;

namespace UltraSmoothAndroid;

internal static class FarmAnimalUpdateOptimizationEngine
{
    private static bool Enabled = true;

    internal static void Configure(bool enabled)
    {
        Enabled = enabled;
    }

    internal static bool Prefix(
        FarmAnimal __instance,
        StardewValley.Buildings.Building currentBuilding,
        GameLocation environment)
    {
        if (!Enabled)
            return true;

        // Hanya berlaku ketika player berada di Farm.
        if (Game1.currentLocation is not Farm)
            return true;

        // Jika referensi kandang tidak tersedia, biarkan vanilla.
        if (currentBuilding == null)
            return true;

        // Prioritas pintu: jika terbuka, update selalu aktif.
        if (currentBuilding.animalDoorOpen.Value)
            return true;

        // Jika pintu tertutup, periksa posisi player.
        // Update aktif jika player berada di dalam kandang ini.
        if (Game1.currentLocation == currentBuilding.GetIndoors())
            return true;

        // Pintu tertutup dan player berada di luar kandang.
        return false;
    }
}
