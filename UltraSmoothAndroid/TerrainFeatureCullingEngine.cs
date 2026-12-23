
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.TerrainFeatures;

namespace UltraSmoothAndroid;

internal static class TerrainFeatureCullingEngine
{
    private static bool EnableTerrainFeatureCulling = true;
    private static int TerrainFeatureMargin = 192;

    private static bool EnableLargeClutterCulling = true;
    private static int LargeClutterMargin = 320;

    private static readonly Dictionary<Type, MethodInfo?> RenderBoundsMethods = new();
    private static readonly Dictionary<Type, MethodInfo?> ForceDrawMethods = new();

    private static readonly BindingFlags InstanceFlags =
        BindingFlags.Instance |
        BindingFlags.Public |
        BindingFlags.NonPublic;

    public static void Configure(
        bool enableTerrainFeatureCulling,
        int terrainFeatureMargin,
        bool enableLargeClutterCulling,
        int largeClutterMargin)
    {
        EnableTerrainFeatureCulling = enableTerrainFeatureCulling;
        TerrainFeatureMargin = Math.Max(0, terrainFeatureMargin);

        EnableLargeClutterCulling = enableLargeClutterCulling;
        LargeClutterMargin = Math.Max(0, largeClutterMargin);
    }

    public static int InstallPatches(
        Harmony harmony,
        IMonitor monitor)
    {
        int patchedCount = 0;

        try
        {
            Assembly gameAssembly = typeof(TerrainFeature).Assembly;

            IEnumerable<Type> terrainTypes;

            try
            {
                terrainTypes = gameAssembly
                    .GetTypes()
                    .Where(type =>
                        type != null &&
                        !type.IsAbstract &&
                        typeof(TerrainFeature).IsAssignableFrom(type))
                    .ToArray();
            }
            catch (ReflectionTypeLoadException ex)
            {
                terrainTypes = ex.Types
                    .Where(type =>
                        type != null &&
                        !type.IsAbstract &&
                        typeof(TerrainFeature).IsAssignableFrom(type))
                    .Cast<Type>()
                    .ToArray();

                monitor.Log(
                    "Some game types could not be loaded while scanning terrain features.",
                    LogLevel.Warn
                );
            }

            var typesToPatch = new HashSet<Type>
            {
                typeof(TerrainFeature)
            };

            foreach (Type type in terrainTypes)
                typesToPatch.Add(type);

            foreach (Type type in typesToPatch)
            {
                try
                {
                    MethodInfo? drawMethod = type.GetMethod(
                        "draw",
                        InstanceFlags | BindingFlags.DeclaredOnly,
                        binder: null,
                        types: new[] { typeof(SpriteBatch) },
                        modifiers: null
                    );

                    if (drawMethod == null)
                        continue;

                    if (!drawMethod.IsVirtual || drawMethod.IsAbstract)
                        continue;

                    harmony.Patch(
                        drawMethod,
                        prefix: new HarmonyMethod(
                            typeof(TerrainFeatureCullingEngine),
                            nameof(DrawPrefix)
                        )
                    );

                    patchedCount++;
                }
                catch (Exception ex)
                {
                    monitor.Log(
                        $"Could not patch terrain draw method for {type.FullName}: {ex.Message}",
                        LogLevel.Warn
                    );
                }
            }

            monitor.Log(
                $"TerrainFeature culling installed on {patchedCount} draw methods.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"TerrainFeature culling installation failed: {ex}",
                LogLevel.Error
            );
        }

        return patchedCount;
    }

    private static bool DrawPrefix(object __instance)
    {
        try
        {
            if (__instance == null)
                return true;

            // This optimization is restricted to the Farm map.
            if (Game1.currentLocation is not Farm)
                return true;

            if (!EnableTerrainFeatureCulling &&
                !EnableLargeClutterCulling)
            {
                return true;
            }

            Type instanceType = __instance.GetType();

            bool isLargeClutter = IsLargeClutter(instanceType);

            if (isLargeClutter && !EnableLargeClutterCulling)
                return true;

            if (!isLargeClutter && !EnableTerrainFeatureCulling)
                return true;

            // Objects which explicitly request forced drawing
            // must always be drawn.
            if (ShouldForceDraw(__instance, instanceType))
                return true;

            if (!TryGetRenderBounds(
                __instance,
                instanceType,
                out Rectangle bounds))
            {
                // Unknown bounds: preserve vanilla drawing.
                return true;
            }

            if (bounds.Width <= 0 || bounds.Height <= 0)
                return true;

            Rectangle viewport = Game1.viewport;

            int margin = isLargeClutter
                ? LargeClutterMargin
                : TerrainFeatureMargin;

            Rectangle expandedViewport = new Rectangle(
                viewport.X - margin,
                viewport.Y - margin,
                viewport.Width + (margin * 2),
                viewport.Height + (margin * 2)
            );

            // Keep vanilla drawing when the object intersects
            // the expanded viewport.
            return expandedViewport.Intersects(bounds);
        }
        catch
        {
            // Fail-safe: never suppress drawing when our
            // visibility check encounters an unexpected error.
            return true;
        }
    }

    private static bool IsLargeClutter(Type type)
    {
        Type? current = type;

        while (current != null)
        {
            string name = current.Name;

            if (name == "LargeTerrainFeature" ||
                name == "ResourceClump")
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static bool ShouldForceDraw(
        object instance,
        Type instanceType)
    {
        try
        {
            MethodInfo? method = GetForceDrawMethod(instanceType);

            if (method == null)
                return false;

            object? result = method.Invoke(instance, null);

            return result is bool value && value;
        }
        catch
        {
            // If the forceDraw check fails, do not force the
            // object to be culled.
            return true;
        }
    }

    private static bool TryGetRenderBounds(
        object instance,
        Type instanceType,
        out Rectangle bounds)
    {
        bounds = Rectangle.Empty;

        try
        {
            MethodInfo? method = GetRenderBoundsMethod(instanceType);

            if (method == null)
                return false;

            object? result = method.Invoke(instance, null);

            if (result is not Rectangle rectangle)
                return false;

            bounds = rectangle;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static MethodInfo? GetRenderBoundsMethod(Type type)
    {
        if (RenderBoundsMethods.TryGetValue(type, out MethodInfo? cached))
            return cached;

        MethodInfo? method = AccessTools.Method(
            type,
            "getRenderBounds",
            Type.EmptyTypes
        );

        RenderBoundsMethods[type] = method;

        return method;
    }

    private static MethodInfo? GetForceDrawMethod(Type type)
    {
        if (ForceDrawMethods.TryGetValue(type, out MethodInfo? cached))
            return cached;

        MethodInfo? method = AccessTools.Method(
            type,
            "forceDraw",
            Type.EmptyTypes
        );

        ForceDrawMethods[type] = method;

        return method;
    }
}
