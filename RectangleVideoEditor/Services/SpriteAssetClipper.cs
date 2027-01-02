using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

public static class SpriteAssetClipper
{
    /// <summary>
    /// Clips a sprite's source region to its asset boundaries.
    /// Returns null if the source region does not overlap the asset.
    /// </summary>
    public static SpriteData? ClipToAsset(
        SpriteData sprite,
        Project project)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(project);

        if (sprite.Width < ProjectValidator.MinimumSpriteWidth ||
            sprite.Width > ProjectValidator.MaximumSpriteWidth ||
            sprite.Height < ProjectValidator.MinimumSpriteHeight ||
            sprite.Height > ProjectValidator.MaximumSpriteHeight)
        {
            throw new InvalidOperationException("Invalid sprite dimensions.");
        }

        SpriteAsset? asset =
            project.SpriteAssets.Find(candidate => candidate.Id == sprite.AssetId)
            ?? project.AnimationAssets.Find(candidate => candidate.Id == sprite.AssetId);

        if (asset == null)
        {
            throw new InvalidOperationException(
                $"Could not find sprite asset with ID {sprite.AssetId}."
            );
        }

        long left = Math.Max(0L, sprite.SourceX);
        long top = Math.Max(0L, sprite.SourceY);

        long right = Math.Min(
            (long)sprite.SourceX + sprite.Width,
            asset.PixelWidth
        );

        long bottom = Math.Min(
            (long)sprite.SourceY + sprite.Height,
            asset.PixelHeight
        );

        if (right <= left || bottom <= top)
            return null;

        int offsetX = (int)(left - sprite.SourceX);
        int offsetY = (int)(top - sprite.SourceY);

        return new SpriteData
        {
            AssetId = sprite.AssetId,

            X = sprite.X + offsetX,
            Y = sprite.Y + offsetY,

            SourceX = (int)left,
            SourceY = (int)top,

            Width = (int)(right - left),
            Height = (int)(bottom - top),

            Rotation = sprite.Rotation,
            OriginX = sprite.OriginX - offsetX,
            OriginY = sprite.OriginY - offsetY,

            HitboxHorizontalFlip = sprite.HitboxHorizontalFlip,
            HitboxVerticalFlip = sprite.HitboxVerticalFlip,
            HitboxRotation = sprite.HitboxRotation,

            OutputClipLeft = sprite.OutputClipLeft,
            OutputClipTop = sprite.OutputClipTop,
            OutputClipRight = sprite.OutputClipRight,
            OutputClipBottom = sprite.OutputClipBottom,

            AlphaThreshold = sprite.AlphaThreshold
        };
    }
}