
using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Rendering;

public static class SpriteRenderPositionCalculator
{
    /// <summary>
    /// Calculates the output position of a sprite's processed bitmap,
    /// including compensation for pixels removed by hitbox clipping.
    /// </summary>
    public static (double X, double Y) CalculateImagePosition(
        SpriteData sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);

        // Calculate the rotation origin's position after the sprite's own rotation.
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
                throw new InvalidOperationException(
                    "Invalid sprite rotation angle."
                );
        }

        // Calculate the sprite pivot in output coordinates.
        double pivotX = sprite.X + sprite.OriginX;
        double pivotY = sprite.Y + sprite.OriginY;

        // Calculate the bitmap's top-left offset after its own rotation.
        double offsetX = -rotatedOriginX;
        double offsetY = -rotatedOriginY;

        // Apply hitbox flips.
        if (sprite.HitboxHorizontalFlip)
            offsetX = -offsetX;

        if (sprite.HitboxVerticalFlip)
            offsetY = -offsetY;

        // Apply hitbox rotation to the bitmap's top-left offset.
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
                throw new InvalidOperationException(
                    "Invalid hitbox rotation angle."
                );
        }

        // Account for pixels removed by hitbox clipping.
        return (
            pivotX + transformedOffsetX + sprite.OutputClipLeft,
            pivotY + transformedOffsetY + sprite.OutputClipTop
        );
    }
}
