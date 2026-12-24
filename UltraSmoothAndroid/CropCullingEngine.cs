
using System;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using XnaRectangle = Microsoft.Xna.Framework.Rectangle;
using XTileRectangle = xTile.Dimensions.Rectangle;

namespace UltraSmoothAndroid;

internal static class CropCullingEngine
{
    private static bool Enabled = true;
    private static int Margin = 192;

    public static void Configure(bool enabled, int margin)
    {
        Enabled = enabled;
        Margin = Math.Max(0, margin);
    }

    public static int InstallPatches(Harmony harmony, IMonitor monitor)
    {
        CullingDiagnosticsEngine.Configure(monitor);

        try
        {
            MethodInfo? drawMethod = AccessTools.Method(
                typeof(Crop),
                "draw",
                new[]
                {
                    typeof(SpriteBatch),
                    typeof(Vector2),
                    typeof(Color),
                    typeof(float)
                }
            );

            if (drawMethod == null)
            {
                monitor.Log(
                    "Crop.draw(SpriteBatch, Vector2, Color, float) was not found.",
                    LogLevel.Warn
                );

                return 0;
            }

            harmony.Patch(
                drawMethod,
                prefix: new HarmonyMethod(
                    typeof(CropCullingEngine),
                    nameof(DrawPrefix)
                )
            );

            monitor.Log(
                "Farm Crop culling installed.",
                LogLevel.Info
            );

            return 1;
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"Crop culling installation failed: {ex}",
                LogLevel.Error
            );

            return 0;
        }
    }

    private static bool DrawPrefix(object __instance)
    {
        try
        {
            if (!Enabled || __instance == null)
                return true;

            if (Game1.currentLocation is not Farm)
                return true;

            object? cropLocation = ReadMember(
                __instance,
                "currentLocation"
            );

            if (cropLocation is not Farm)
                return true;

            object? positionValue = ReadMember(
                __instance,
                "drawPosition"
            );

            if (positionValue is not Vector2 drawPosition)
                return true;

            if (drawPosition == Vector2.Zero)
                return true;

            // Crop sprites are taller than their occupied tile.
            // Use generous bounds to protect tall and animated crops.
            XnaRectangle bounds = new XnaRectangle(
                (int)Math.Floor(drawPosition.X - 64f),
                (int)Math.Floor(drawPosition.Y - 144f),
                128,
                192
            );

            XnaRectangle viewport = GetViewport();
            XnaRectangle expanded = Expand(viewport, Margin);

            bool visible = expanded.Intersects(bounds);

            CullingDiagnosticsEngine.Record(
                CullingCategory.Crop,
                visible
            );

            return visible;
        }
        catch
        {
            // Fail open if location or render position is uncertain.
            return true;
        }
    }

    private static object? ReadMember(object instance, string name)
    {
        Type type = instance.GetType();

        PropertyInfo? property = AccessTools.Property(type, name);

        if (property != null)
            return property.GetValue(instance);

        FieldInfo? field = AccessTools.Field(type, name);

        return field?.GetValue(instance);
    }

    private static XnaRectangle GetViewport()
    {
        XTileRectangle viewport = Game1.viewport;

        return new XnaRectangle(
            viewport.X,
            viewport.Y,
            viewport.Width,
            viewport.Height
        );
    }

    private static XnaRectangle Expand(
        XnaRectangle rectangle,
        int margin)
    {
        return new XnaRectangle(
            rectangle.X - margin,
            rectangle.Y - margin,
            rectangle.Width + margin * 2,
            rectangle.Height + margin * 2
        );
    }
}
