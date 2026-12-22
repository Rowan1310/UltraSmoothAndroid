
namespace UltraSmoothAndroid;

internal class ModConfig
{
    public bool EnableContextTagCache { get; set; } = true;

    public int MaxCacheEntries { get; set; } = 4096;

    public bool EnableFarmAnimalOffscreenCulling { get; set; } = true;

    public int FarmAnimalCullingMargin { get; set; } = 192;

    public bool EnableFarmBuildingOffscreenCulling { get; set; } = true;

    public int FarmBuildingCullingMargin { get; set; } = 256;

    public bool EnableFarmAnimalUpdateOptimization { get; set; } = true;

    // Farm camera smoothing
    public bool EnableFarmCameraSmoothing { get; set; } = true;

    public float FarmCameraSmoothingSpeed { get; set; } = 8f;
}
