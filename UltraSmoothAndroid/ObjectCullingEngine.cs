
using System;
using System.Collections.Generic;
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

internal static class ObjectCullingEngine
{
    private static bool Enabled = true;
    private static int Margin = 256;

    private static readonly BindingFlags MemberFlags =
        BindingFlags.Instance |
        BindingFlags.Public |
        BindingFlags.NonPublic;

    public static void Configure(bool enabled, int margin)
    {
        Enabled = enabled;
        Margin = Math.Max(0, margin);
    }

    public static int InstallPatches(Harmony harmony, IMonitor monitor)
    {
        CullingDiagnosticsEngine.Configure(monitor);

        int patched = 0;

        try
        {
            Assembly assembly = typeof(StardewValley.Object).Assembly;

            Type[] types;

            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = Array.FindAll(
                    ex.Types,
                    type => type != null
                )!;
            }

            var candidates = new HashSet<Type>
            {
                typeof(StardewValley.Object)
            };

            foreach (Type type in types)
            {
                if (type == null || type.IsAbstract)
                    continue;

                if (typeof(StardewValley.Object).IsAssignableFrom(type))
                    candidates.Add(type);
            }

            Type[] tileDrawParameters =
            {
                typeof(SpriteBatch),
                typeof(int),
                typeof(int),
                typeof(float)
            };

            Type[] pixelDrawParameters =
            {
                typeof(SpriteBatch),
                typeof(int),
                typeof(int),
                typeof(float),
                typeof(float)
            };

            foreach (Type type in candidates)
            {
                PatchDrawMethod(
                    harmony,
                    monitor,
                    type,
                    tileDrawParameters,
                    ref patched
                );

                PatchDrawMethod(
                    harmony,
                    monitor,
                    type,
                    pixelDrawParameters,
                    ref patched
                );
            }

            monitor.Log(
                $"Farm Object culling installed on {patched} draw methods.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"Object culling installation failed: {ex}",
                LogLevel.Error
            );
        }

        return patched;
    }

    private static void PatchDrawMethod(
        Harmony harmony,
        IMonitor monitor,
        Type type,
        Type[] parameters,
        ref int patched)
    {
        try
        {
            MethodInfo? method = type.GetMethod(
                "draw",
                MemberFlags | BindingFlags.DeclaredOnly,
                binder: null,
                types: parameters,
                modifiers: null
            );

            if (method == null ||
                !method.IsVirtual ||
                method.IsAbstract)
            {
                return;
            }

            harmony.Patch(
                method,
                prefix: new HarmonyMethod(
                    typeof(ObjectCullingEngine),
                    nameof(DrawPrefix)
                )
            );

            patched++;
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"Could not patch Object draw for {type.FullName}: {ex.Message}",
                LogLevel.Warn
            );
        }
    }

    private static bool DrawPrefix(
        object __instance,
        MethodBase __originalMethod,
        object[] __args)
    {
        try
        {
            if (!Enabled || __instance == null)
                return true;

            if (Game1.currentLocation is not Farm)
                return true;

            // Avoid culling during events, where special drawing may occur.
            if (Game1.eventUp)
                return true;

            if (!IsLocatedOnFarm(__instance))
                return true;

            if (__args == null || __args.Length < 3)
                return true;

            if (__args[1] is not int x ||
                __args[2] is not int y)
            {
                return true;
            }

            bool pixelCoordinates =
                __originalMethod.GetParameters().Length == 5;

            int worldX = pixelCoordinates ? x : x * 64;
            int worldY = pixelCoordinates ? y : y * 64;

            // Conservative bounds: objects can draw beyond their tile,
            // especially tall big craftables and decorative objects.
            XnaRectangle bounds = new XnaRectangle(
                worldX - 128,
                worldY - 256,
                256,
                320
            );

            XnaRectangle viewport = GetViewport();
            XnaRectangle expanded = Expand(viewport, Margin);

            bool visible = expanded.Intersects(bounds);

            CullingDiagnosticsEngine.Record(
                CullingCategory.Object,
                visible
            );

            return visible;
        }
        catch
        {
            // Fail open: never suppress vanilla drawing on uncertainty.
            return true;
        }
    }

    private static bool IsLocatedOnFarm(object instance)
    {
        try
        {
            object? location = ReadMember(instance, "Location");

            if (location == null)
                return false;

            return location is Farm;
        }
        catch
        {
            return false;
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
