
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

    // TerrainFeature
    public bool EnableFarmTerrainFeatureCulling { get; set; } = true;
    public int FarmTerrainFeatureCullingMargin { get; set; } = 192;

    // Large terrain features and resource clumps
    public bool EnableFarmLargeClutterCulling { get; set; } = true;
    public int FarmLargeClutterCullingMargin { get; set; } = 320;

    // Object
    public bool EnableFarmObjectCulling { get; set; } = true;
    public int FarmObjectCullingMargin { get; set; } = 256;

    // Crop
    public bool EnableFarmCropCulling { get; set; } = true;
    public int FarmCropCullingMargin { get; set; } = 192;

    // Farm camera
    public bool EnableFarmCameraSmoothing { get; set; } = true;
    public float FarmCameraSmoothingSpeed { get; set; } = 8f;

    // Other maps camera
    public bool EnableOtherMapsCameraSmoothing { get; set; } = true;
    public float OtherMapsCameraSmoothingSpeed { get; set; } = 8f;
}
