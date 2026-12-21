
using StardewValley;
using StardewValley.Buildings;

namespace UltraSmoothAndroid;

/// <summary>
/// Suppresses indoor farm animal updates while the player is
/// outside the animal building and its door is closed.
/// Only applies while the player is on the Farm map.
/// </summary>
internal static class FarmAnimalUpdateOptimizationEngine
{
    private static bool Enabled = true;

    internal static void Configure(bool enabled)
    {
        Enabled = enabled;
    }

    internal static bool Prefix(
        FarmAnimal __instance,
        Building parentBuilding,
        GameLocation environment)
    {
        if (!Enabled)
            return true;

        // Never interfere outside the Farm map.
        if (Game1.currentLocation is not Farm)
            return true;

        // Fail open if the building reference is unavailable.
        if (parentBuilding == null)
            return true;

        // Open door: allow normal animal updates.
        if (parentBuilding.animalDoorOpen.Value)
            return true;

        // Closed door: allow updates if the player is inside
        // this exact animal building.
        if (Game1.currentLocation == parentBuilding.GetIndoors())
            return true;

        // Closed door + player outside this building.
        return false;
    }
}
