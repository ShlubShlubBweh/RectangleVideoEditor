using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Provides coordinate transformations for effect hitboxes.
/// For sprites, this class determines how much to remove from each edge, while `/Rendering/SpritePixelTransformService` will perform the removal.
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
    /// Calculates the pixel-aligned output-space bounds of the transformed
    /// hitbox body.
    ///
    /// The body's position is rounded to the nearest integer pixel,
    /// while its dimensions remain unchanged (or are swapped for
    /// quarter-turn rotations).
    /// </summary>
    public static (int Left, int Top, int Right, int Bottom)
        GetPixelAlignedBodyBounds(Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(hitbox);

        var bounds = GetTransformedBodyBounds(hitbox);

        int left = PixelRoundingService.RoundPosition(bounds.Left);
        int top = PixelRoundingService.RoundPosition(bounds.Top);

        int width;
        int height;

        switch (hitbox.Rotation)
        {
            case 0:
            case 180:
                width = hitbox.BodyWidth;
                height = hitbox.BodyHeight;
                break;

            case 90:
            case 270:
                width = hitbox.BodyHeight;
                height = hitbox.BodyWidth;
                break;

            default:
                throw new InvalidOperationException(
                    "Invalid hitbox rotation angle."
                );
        }

        return (
            left,
            top,
            checked(left + width),
            checked(top + height)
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

    /// <summary>
    /// Transforms a sprite's pivot position and stores the hitbox
    /// transformations that must subsequently be applied to its pixels.
    ///
    /// The sprite's own rotation and pivot remain unchanged.
    /// </summary>
    public static SpriteData TransformSprite(
        SpriteData sprite,
        Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(hitbox);

        // The sprite's pivot in effect-local coordinates.
        double pivotX = sprite.X + sprite.OriginX;
        double pivotY = sprite.Y + sprite.OriginY;

        // Transform the pivot into output coordinates.
        var transformedPivot = TransformPoint(
            pivotX,
            pivotY,
            hitbox
        );

        return new SpriteData
        {
            AssetId = sprite.AssetId,

            // Keep the sprite's pivot offset unchanged.
            // Its position is adjusted so that the transformed pivot
            // remains correctly positioned.
            X = transformedPivot.X - sprite.OriginX,
            Y = transformedPivot.Y - sprite.OriginY,

            SourceX = sprite.SourceX,
            SourceY = sprite.SourceY,

            Width = sprite.Width,
            Height = sprite.Height,

            // Preserve the sprite's own rotation and pivot.
            Rotation = sprite.Rotation,
            OriginX = sprite.OriginX,
            OriginY = sprite.OriginY,

            AlphaThreshold = sprite.AlphaThreshold,

            // The renderer will apply these after the sprite's own rotation.
            HitboxHorizontalFlip = hitbox.HorizontalFlip,
            HitboxVerticalFlip = hitbox.VerticalFlip,
            HitboxRotation = hitbox.Rotation
        };
    }

    /// <summary>
    /// Transforms a rectangle into output coordinates and optionally clips it
    /// against the pixel-aligned hitbox body.
    ///
    /// Returns null when the rectangle is completely outside the body
    /// or has no remaining visible pixels.
    /// </summary>
    public static RectangleData? TransformAndClipRectangle(
        RectangleData rectangle,
        Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(rectangle);
        ArgumentNullException.ThrowIfNull(hitbox);

        RectangleData transformed = TransformRectangle(rectangle, hitbox);

        // Align the rectangle's position to the pixel grid.
        transformed.X = PixelRoundingService.RoundPosition(transformed.X);
        transformed.Y = PixelRoundingService.RoundPosition(transformed.Y);

        // Clipping is optional.
        if (!hitbox.ClipToBody)
            return transformed;

        var bodyBounds = GetPixelAlignedBodyBounds(hitbox);

        int rectangleLeft = checked((int)transformed.X);
        int rectangleTop = checked((int)transformed.Y);

        int rectangleRight = checked(rectangleLeft + transformed.Width);
        int rectangleBottom = checked(rectangleTop + transformed.Height);

        // Calculate the intersection.
        int left = Math.Max(rectangleLeft, bodyBounds.Left);
        int top = Math.Max(rectangleTop, bodyBounds.Top);

        int right = Math.Min(rectangleRight, bodyBounds.Right);
        int bottom = Math.Min(rectangleBottom, bodyBounds.Bottom);

        // No complete pixels remain inside the hitbox.
        if (right <= left || bottom <= top)
            return null;

        return new RectangleData
        {
            X = left,
            Y = top,

            Width = right - left,
            Height = bottom - top,

            ColorIndex = transformed.ColorIndex
        };
    }

    /// <summary>
    /// Calculates how many pixels must be removed from each edge of an
    /// already transformed sprite to fit it inside the pixel-aligned hitbox body.
    /// Returns null when the sprite has no pixels fully inside the body.
    /// </summary>
    public static (int Left, int Top, int Right, int Bottom)?
        GetSpriteOutputClip(SpriteData sprite, Hitbox hitbox)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(hitbox);

        if (sprite.Width <= 0 || sprite.Height <= 0)
            throw new InvalidOperationException("Invalid sprite dimensions.");

        if (sprite.Rotation != 0 &&
            sprite.Rotation != 90 &&
            sprite.Rotation != 180 &&
            sprite.Rotation != 270)
        {
            throw new InvalidOperationException("Invalid sprite rotation angle.");
        }

        if (sprite.HitboxRotation != 0 &&
            sprite.HitboxRotation != 90 &&
            sprite.HitboxRotation != 180 &&
            sprite.HitboxRotation != 270)
        {
            throw new InvalidOperationException("Invalid hitbox rotation angle.");
        }

        // Determine the output bitmap dimensions after both rotations.
        int rotatedWidth =
            sprite.Rotation == 90 || sprite.Rotation == 270
                ? sprite.Height
                : sprite.Width;

        int rotatedHeight =
            sprite.Rotation == 90 || sprite.Rotation == 270
                ? sprite.Width
                : sprite.Height;

        int outputWidth =
            sprite.HitboxRotation == 90 || sprite.HitboxRotation == 270
                ? rotatedHeight
                : rotatedWidth;

        int outputHeight =
            sprite.HitboxRotation == 90 || sprite.HitboxRotation == 270
                ? rotatedWidth
                : rotatedHeight;

        // Calculate the sprite's pivot in output coordinates.
        double pivotX = sprite.X + sprite.OriginX;
        double pivotY = sprite.Y + sprite.OriginY;

        // Calculate the sprite origin after its own rotation.
        double rotatedOriginX;
        double rotatedOriginY;

        switch (sprite.Rotation)
        {
            case 0:
                rotatedOriginX = sprite.OriginX;
                rotatedOriginY = sprite.OriginY;
                break;

            case 90:
                rotatedOriginX = sprite.Height - sprite.OriginY;
                rotatedOriginY = sprite.OriginX;
                break;

            case 180:
                rotatedOriginX = sprite.Width - sprite.OriginX;
                rotatedOriginY = sprite.Height - sprite.OriginY;
                break;

            case 270:
                rotatedOriginX = sprite.OriginY;
                rotatedOriginY = sprite.Width - sprite.OriginX;
                break;

            default:
                throw new InvalidOperationException("Invalid sprite rotation angle.");
        }

        double offsetX = -rotatedOriginX;
        double offsetY = -rotatedOriginY;

        if (sprite.HitboxHorizontalFlip)
            offsetX = -offsetX;

        if (sprite.HitboxVerticalFlip)
            offsetY = -offsetY;

        double transformedOffsetX;
        double transformedOffsetY;

        switch (sprite.HitboxRotation)
        {
            case 0:
                transformedOffsetX = offsetX;
                transformedOffsetY = offsetY;
                break;

            case 90:
                transformedOffsetX = -offsetY;
                transformedOffsetY = offsetX;
                break;

            case 180:
                transformedOffsetX = -offsetX;
                transformedOffsetY = -offsetY;
                break;

            case 270:
                transformedOffsetX = offsetY;
                transformedOffsetY = -offsetX;
                break;

            default:
                throw new InvalidOperationException("Invalid hitbox rotation angle.");
        }

        double imageX = pivotX + transformedOffsetX;
        double imageY = pivotY + transformedOffsetY;

        if (!double.IsFinite(imageX) || !double.IsFinite(imageY))
            throw new InvalidOperationException("Invalid transformed sprite position.");

        // Without clipping, the entire transformed bitmap remains visible.
        if (!hitbox.ClipToBody)
            return (0, 0, 0, 0);

        var body = GetPixelAlignedBodyBounds(hitbox);

        // Find the first and last output pixel positions whose entire
        // one-pixel area is contained within the hitbox body.
        int keepLeft = Math.Clamp(
            checked((int)Math.Ceiling(body.Left - imageX)),
            0,
            outputWidth);

        int keepTop = Math.Clamp(
            checked((int)Math.Ceiling(body.Top - imageY)),
            0,
            outputHeight);

        int keepRight = Math.Clamp(
            checked((int)Math.Floor(body.Right - imageX)),
            0,
            outputWidth);

        int keepBottom = Math.Clamp(
            checked((int)Math.Floor(body.Bottom - imageY)),
            0,
            outputHeight);

        // No complete pixels remain inside the hitbox.
        if (keepRight <= keepLeft || keepBottom <= keepTop)
            return null;

        return (
            keepLeft,
            keepTop,
            outputWidth - keepRight,
            outputHeight - keepBottom
        );
    }
}