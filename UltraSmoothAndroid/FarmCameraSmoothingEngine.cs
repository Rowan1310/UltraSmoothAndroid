
using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;

namespace UltraSmoothAndroid;

/// <summary>
/// Smooths camera movement independently from player movement.
/// Only affects the Farm map.
/// </summary>
internal static class FarmCameraSmoothingEngine
{
    private static bool Enabled = true;
    private static float SmoothingSpeed = 8f;

    private static bool Initialized;
    private static float CameraX;
    private static float CameraY;

    private static long LastTimestamp;

    internal struct PatchState
    {
        internal bool ForceSnap;
    }

    internal static void Configure(bool enabled, float smoothingSpeed)
    {
        Enabled = enabled;
        SmoothingSpeed = Math.Clamp(smoothingSpeed, 2f, 30f);

        Reset();
    }

    internal static void Reset()
    {
        Initialized = false;
        LastTimestamp = 0;
    }

    internal static void Prefix(out PatchState __state)
    {
        __state = new PatchState
        {
            ForceSnap = Game1.forceSnapOnNextViewportUpdate
        };
    }

    internal static void Postfix(
        bool __0,
        Point __1,
        PatchState __state)
    {
        if (!Enabled)
            return;

        // Hanya bekerja pada map Farm.
        if (Game1.currentLocation is not Farm farm)
        {
            Reset();
            return;
        }

        // Jangan mengubah kamera ketika sedang dibekukan.
        if (Game1.viewportFreeze && !__0)
        {
            Reset();
            return;
        }

        // Pertahankan kamera vanilla saat event,
        // minigame, atau proses warp berlangsung.
        if (Game1.eventUp ||
            Game1.currentMinigame != null ||
            Game1.isWarping)
        {
            Reset();
            return;
        }

        int viewportWidth = Game1.viewport.Width;
        int viewportHeight = Game1.viewport.Height;

        int mapWidth = farm.Map.DisplayWidth;
        int mapHeight = farm.Map.DisplayHeight;

        // Target kamera berasal langsung dari centerPoint,
        // bukan dari kecepatan gerak player.
        float targetX = __1.X - viewportWidth / 2f;
        float targetY = __1.Y - viewportHeight / 2f;

        // Batasi kamera sesuai ukuran map.
        if (mapWidth <= viewportWidth)
        {
            targetX = (mapWidth - viewportWidth) / 2f;
        }
        else
        {
            targetX = Math.Clamp(
                targetX,
                0f,
                mapWidth - viewportWidth
            );
        }

        if (mapHeight <= viewportHeight)
        {
            targetY = (mapHeight - viewportHeight) / 2f;
        }
        else
        {
            targetY = Math.Clamp(
                targetY,
                0f,
                mapHeight - viewportHeight
            );
        }

        // Snap tetap dilakukan saat game meminta snap,
        // misalnya setelah perpindahan lokasi.
        if (__state.ForceSnap || !Initialized)
        {
            Snap(targetX, targetY);
            return;
        }

        long now = Stopwatch.GetTimestamp();

        float deltaTime =
            (float)(now - LastTimestamp) /
            Stopwatch.Frequency;

        LastTimestamp = now;

        // Hindari lonjakan delta time.
        deltaTime = Math.Clamp(deltaTime, 0.001f, 0.1f);

        // Exponential smoothing berbasis waktu.
        float alpha =
            1f - MathF.Exp(-SmoothingSpeed * deltaTime);

        CameraX += (targetX - CameraX) * alpha;
        CameraY += (targetY - CameraY) * alpha;

        ApplyCameraPosition();
    }

    private static void Snap(float x, float y)
    {
        CameraX = x;
        CameraY = y;

        Initialized = true;
        LastTimestamp = Stopwatch.GetTimestamp();

        ApplyCameraPosition();
    }

    private static void ApplyCameraPosition()
    {
        Game1.currentViewportTarget =
            new Vector2(CameraX, CameraY);

        Game1.viewportPositionLerp =
            new Vector2(CameraX, CameraY);

        Game1.viewport.X = (int)CameraX;
        Game1.viewport.Y = (int)CameraY;
    }
}
