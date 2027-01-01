using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Provides coordinate transformations for effect hitboxes.
/// </summary>
public static class HitboxTransformService
{
    /// <summary>
    /// Transforms a point from effect-local coordinates
    /// into video-output coordinates.
    ///
    /// Transform order:
    /// 1. Horizontal and vertical flips around the hitbox origin.
    /// 2. Clockwise rotation around the hitbox origin.
    /// 3. Translation to the hitbox origin's output position.
    /// </summary>
    public static (double X, double Y) TransformPoint(
        double x,
        double y,
        Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(hitbox);

        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new ArgumentOutOfRangeException(
                nameof(x),
                "Point coordinates must be finite."
            );
        }

        if (!double.IsFinite(hitbox.OriginX) ||
            !double.IsFinite(hitbox.OriginY))
        {
            throw new InvalidOperationException(
                "Hitbox origin coordinates must be finite."
            );
        }

        // Apply flips in the original, unrotated coordinate system.
        if (hitbox.HorizontalFlip)
            x = -x;

        if (hitbox.VerticalFlip)
            y = -y;

        // Apply clockwise rotation around the hitbox origin.
        double rotatedX;
        double rotatedY;

        switch (hitbox.Rotation)
        {
            case 0:
                rotatedX = x;
                rotatedY = y;
                break;

            case 90:
                rotatedX = -y;
                rotatedY = x;
                break;

            case 180:
                rotatedX = -x;
                rotatedY = -y;
                break;

            case 270:
                rotatedX = y;
                rotatedY = -x;
                break;

            default:
                throw new InvalidOperationException(
                    "Invalid hitbox rotation angle."
                );
        }

        // Translate the transformed point to the hitbox origin.
        return (
            hitbox.OriginX + rotatedX,
            hitbox.OriginY + rotatedY
        );
    }
}