using System;
using System.Collections.Generic;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Calculates automatic hitbox body dimensions from an effect's drawing commands.
/// </summary>
public static class AutomaticHitboxSizer
{
    public static void Update(
        Hitbox hitbox,
        IReadOnlyList<DrawCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(hitbox);
        ArgumentNullException.ThrowIfNull(commands);

        if (hitbox.BodySizingMode != EffectHitboxBodySizingMode.Automatic)
        {
            throw new InvalidOperationException(
                "Automatic hitbox sizing can only be applied to hitboxes using Automatic mode.");
        }

        if (!double.IsFinite(hitbox.OriginX) ||
            !double.IsFinite(hitbox.OriginY))
        {
            throw new InvalidOperationException(
                "Hitbox origin coordinates must be finite.");
        }

        bool hasBounds = false;

        double minX = 0;
        double minY = 0;
        double maxX = 0;
        double maxY = 0;

        foreach (DrawCommand command in commands)
        {
            switch (command)
            {
                case RectangleData rectangle:
                    AddRectangleBounds(
                        rectangle,
                        ref hasBounds,
                        ref minX,
                        ref minY,
                        ref maxX,
                        ref maxY);
                    break;

                case SpriteData sprite:
                    AddSpriteBounds(
                        sprite,
                        ref hasBounds,
                        ref minX,
                        ref minY,
                        ref maxX,
                        ref maxY);
                    break;

                case null:
                    throw new InvalidOperationException(
                        "An effect drawing command cannot be null.");

                default:
                    throw new NotSupportedException(
                        $"Unsupported drawing command type: {command.GetType().Name}");
            }
        }

        if (!hasBounds)
        {
            hitbox.BodyOffsetX = 0;
            hitbox.BodyOffsetY = 0;
            hitbox.BodyWidth = 0;
            hitbox.BodyHeight = 0;
            return;
        }

        // Round outward to ensure the body fully contains the drawing bounds.
        int left = PixelRoundingService.RoundOutwardMinimum(minX);
        int top = PixelRoundingService.RoundOutwardMinimum(minY);
        int right = PixelRoundingService.RoundOutwardMaximum(maxX);
        int bottom = PixelRoundingService.RoundOutwardMaximum(maxY);

        hitbox.BodyOffsetX = left;
        hitbox.BodyOffsetY = top;

        hitbox.BodyWidth = ToInt32((double)right - left);
        hitbox.BodyHeight = ToInt32((double)bottom - top);
    }

    private static void AddRectangleBounds(
        RectangleData rectangle,
        ref bool hasBounds,
        ref double minX,
        ref double minY,
        ref double maxX,
        ref double maxY)
    {
        if (rectangle.Width < 0 || rectangle.Height < 0)
        {
            throw new InvalidOperationException(
                "Drawing command dimensions cannot be negative.");
        }

        AddBounds(
            rectangle.X,
            rectangle.Y,
            (double)rectangle.X + rectangle.Width,
            (double)rectangle.Y + rectangle.Height,
            ref hasBounds,
            ref minX,
            ref minY,
            ref maxX,
            ref maxY);
    }

    private static void AddSpriteBounds(
        SpriteData sprite,
        ref bool hasBounds,
        ref double minX,
        ref double minY,
        ref double maxX,
        ref double maxY)
    {
        if (sprite.Width < 0 || sprite.Height < 0)
        {
            throw new InvalidOperationException(
                "Drawing command dimensions cannot be negative.");
        }

        if (!double.IsFinite(sprite.OriginX) ||
            !double.IsFinite(sprite.OriginY))
        {
            throw new InvalidOperationException(
                "Sprite rotation origin coordinates must be finite.");
        }

        double pivotX = sprite.X + sprite.OriginX;
        double pivotY = sprite.Y + sprite.OriginY;

        (double X, double Y)[] corners =
        {
            (sprite.X, sprite.Y),
            ((double)sprite.X + sprite.Width, sprite.Y),
            (sprite.X, (double)sprite.Y + sprite.Height),
            ((double)sprite.X + sprite.Width,
             (double)sprite.Y + sprite.Height)
        };

        foreach ((double X, double Y) corner in corners)
        {
            double relativeX = corner.X - pivotX;
            double relativeY = corner.Y - pivotY;

            double rotatedX;
            double rotatedY;

            switch (sprite.Rotation)
            {
                case 0:
                    rotatedX = relativeX;
                    rotatedY = relativeY;
                    break;

                case 90:
                    rotatedX = -relativeY;
                    rotatedY = relativeX;
                    break;

                case 180:
                    rotatedX = -relativeX;
                    rotatedY = -relativeY;
                    break;

                case 270:
                    rotatedX = relativeY;
                    rotatedY = -relativeX;
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unsupported sprite rotation: {sprite.Rotation}.");
            }

            double transformedX = pivotX + rotatedX;
            double transformedY = pivotY + rotatedY;

            AddPoint(
                transformedX,
                transformedY,
                ref hasBounds,
                ref minX,
                ref minY,
                ref maxX,
                ref maxY);
        }
    }

    private static void AddBounds(
        double left,
        double top,
        double right,
        double bottom,
        ref bool hasBounds,
        ref double minX,
        ref double minY,
        ref double maxX,
        ref double maxY)
    {
        AddPoint(
            left,
            top,
            ref hasBounds,
            ref minX,
            ref minY,
            ref maxX,
            ref maxY);

        AddPoint(
            right,
            bottom,
            ref hasBounds,
            ref minX,
            ref minY,
            ref maxX,
            ref maxY);
    }

    private static void AddPoint(
        double x,
        double y,
        ref bool hasBounds,
        ref double minX,
        ref double minY,
        ref double maxX,
        ref double maxY)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new InvalidOperationException(
                "Drawing command bounds must be finite.");
        }

        if (!hasBounds)
        {
            minX = maxX = x;
            minY = maxY = y;
            hasBounds = true;
            return;
        }

        minX = Math.Min(minX, x);
        minY = Math.Min(minY, y);
        maxX = Math.Max(maxX, x);
        maxY = Math.Max(maxY, y);
    }

    private static int ToInt32(double value)
    {
        if (!double.IsFinite(value) ||
            value < int.MinValue ||
            value > int.MaxValue)
        {
            throw new InvalidOperationException(
                "Calculated hitbox dimensions exceed the supported integer range.");
        }

        return (int)value;
    }
}