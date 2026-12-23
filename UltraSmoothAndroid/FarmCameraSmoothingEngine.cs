
using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;

namespace UltraSmoothAndroid;

/// <summary>
/// Smooths camera movement on the Farm and other maps.
/// Farm and non-Farm maps use independent settings.
/// </summary>
internal static class FarmCameraSmoothingEngine
{
    // 1.5 tiles: compensation for the left toolbar.
    private const int LeftToolbarCompensation = 96;

    private static bool FarmEnabled = true;
    private static bool OtherMapsEnabled = true;

    private static float FarmSpeed = 8f;
    private static float OtherMapsSpeed = 8f;

    private static bool Initialized;
    private static float CameraX;
    private static float CameraY;

    private static GameLocation? PreviousLocation;
    private static long LastTimestamp;

    internal struct PatchState
    {
        internal bool ForceSnap;
    }

    internal static void Configure(
        bool farmEnabled,
        float farmSpeed,
        bool otherMapsEnabled,
        float otherMapsSpeed)
    {
        FarmEnabled = farmEnabled;
        FarmSpeed = Math.Clamp(farmSpeed, 2f, 30f);

        OtherMapsEnabled = otherMapsEnabled;
        OtherMapsSpeed = Math.Clamp(otherMapsSpeed, 2f, 30f);

        Reset();
    }

    internal static void Reset()
    {
        Initialized = false;
        PreviousLocation = null;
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
        GameLocation? location = Game1.currentLocation;

        if (location == null)
        {
            Reset();
            return;
        }

        bool isFarm = location is Farm;

        bool enabled = isFarm
            ? FarmEnabled
            : OtherMapsEnabled;

        if (!enabled)
        {
            Reset();
            return;
        }

        if (Game1.viewportFreeze && !__0)
        {
            Reset();
            return;
        }

        // Preserve vanilla camera behavior during events,
        // minigames, and warping.
        if (Game1.eventUp ||
            Game1.currentMinigame != null ||
            Game1.isWarping)
        {
            Reset();
            return;
        }

        int viewportWidth = Game1.viewport.Width;
        int viewportHeight = Game1.viewport.Height;

        int mapWidth = location.Map.DisplayWidth;
        int mapHeight = location.Map.DisplayHeight;

        float targetX = __1.X - viewportWidth / 2f;
        float targetY = __1.Y - viewportHeight / 2f;

        // Compensate for the toolbar covering the left edge.
        // The correction is applied only at the left map boundary.
        if (mapWidth <= viewportWidth)
        {
            targetX =
                (mapWidth - viewportWidth) / 2f
                - LeftToolbarCompensation / 2f;
        }
        else
        {
            targetX = Math.Clamp(
                targetX,
                -LeftToolbarCompensation,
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

        // Snap when changing maps or when requested by the game.
        if (__state.ForceSnap ||
            !Initialized ||
            !ReferenceEquals(PreviousLocation, location))
        {
            Snap(targetX, targetY, location);
            return;
        }

        long now = Stopwatch.GetTimestamp();

        float deltaTime =
            (float)(now - LastTimestamp) /
            Stopwatch.Frequency;

        LastTimestamp = now;

        deltaTime = Math.Clamp(deltaTime, 0.001f, 0.1f);

        float smoothingSpeed = isFarm
            ? FarmSpeed
            : OtherMapsSpeed;

        float alpha =
            1f - MathF.Exp(-smoothingSpeed * deltaTime);

        CameraX += (targetX - CameraX) * alpha;
        CameraY += (targetY - CameraY) * alpha;

        ApplyCameraPosition();
    }

    private static void Snap(
        float x,
        float y,
        GameLocation location)
    {
        CameraX = x;
        CameraY = y;

        PreviousLocation = location;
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
