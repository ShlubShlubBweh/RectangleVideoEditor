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

    /// <summary>
    /// Calculates the axis-aligned output-space bounds of the transformed
    /// hitbox body.
    /// </summary>
    public static (double Left, double Top, double Right, double Bottom)
        GetTransformedBodyBounds(Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(hitbox);

        if (hitbox.BodyWidth < 0 || hitbox.BodyHeight < 0)
        {
            throw new InvalidOperationException(
                "Hitbox body dimensions cannot be negative."
            );
        }

        double left = hitbox.BodyOffsetX;
        double top = hitbox.BodyOffsetY;

        double right = left + hitbox.BodyWidth;
        double bottom = top + hitbox.BodyHeight;

        var topLeft = TransformPoint(left, top, hitbox);
        var topRight = TransformPoint(right, top, hitbox);
        var bottomLeft = TransformPoint(left, bottom, hitbox);
        var bottomRight = TransformPoint(right, bottom, hitbox);

        return (
            Math.Min(
                Math.Min(topLeft.X, topRight.X),
                Math.Min(bottomLeft.X, bottomRight.X)
            ),
            Math.Min(
                Math.Min(topLeft.Y, topRight.Y),
                Math.Min(bottomLeft.Y, bottomRight.Y)
            ),
            Math.Max(
                Math.Max(topLeft.X, topRight.X),
                Math.Max(bottomLeft.X, bottomRight.X)
            ),
            Math.Max(
                Math.Max(topLeft.Y, topRight.Y),
                Math.Max(bottomLeft.Y, bottomRight.Y)
            )
        );
    }

    /// <summary>
    /// Transforms a rectangle from effect-local coordinates
    /// into video-output coordinates.
    ///
    /// All four corners are transformed so that hitbox rotation
    /// and flips produce the correct resulting rectangle.
    /// </summary>
    public static RectangleData TransformRectangle(
        RectangleData rectangle,
        Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(rectangle);
        ArgumentNullException.ThrowIfNull(hitbox);

        // Transform all four corners of the original rectangle.
        var topLeft = TransformPoint(
            rectangle.X,
            rectangle.Y,
            hitbox
        );

        var topRight = TransformPoint(
            rectangle.X + rectangle.Width,
            rectangle.Y,
            hitbox
        );

        var bottomLeft = TransformPoint(
            rectangle.X,
            rectangle.Y + rectangle.Height,
            hitbox
        );

        var bottomRight = TransformPoint(
            rectangle.X + rectangle.Width,
            rectangle.Y + rectangle.Height,
            hitbox
        );

        // Find the resulting axis-aligned bounds.
        double minX = Math.Min(
            Math.Min(topLeft.X, topRight.X),
            Math.Min(bottomLeft.X, bottomRight.X)
        );

        double minY = Math.Min(
            Math.Min(topLeft.Y, topRight.Y),
            Math.Min(bottomLeft.Y, bottomRight.Y)
        );

        double maxX = Math.Max(
            Math.Max(topLeft.X, topRight.X),
            Math.Max(bottomLeft.X, bottomRight.X)
        );

        double maxY = Math.Max(
            Math.Max(topLeft.Y, topRight.Y),
            Math.Max(bottomLeft.Y, bottomRight.Y)
        );

        return new RectangleData
        {
            X = minX,
            Y = minY,

            Width = checked((int)(maxX - minX)),
            Height = checked((int)(maxY - minY)),

            ColorIndex = rectangle.ColorIndex
        };
    }
}