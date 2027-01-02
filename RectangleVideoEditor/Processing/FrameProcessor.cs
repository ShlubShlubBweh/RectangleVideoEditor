using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Processing;

/// <summary>
/// Processes a FrameData object, then returns the result as a ProcessedFrame object.
/// </summary>
internal class FrameProcessor
{
    public ProcessedFrame Process(FrameData sourceFrame, Project project)
    {
        ArgumentNullException.ThrowIfNull(sourceFrame);
        ArgumentNullException.ThrowIfNull(project);


        if (project.Palette == null ||
            project.Palette.PaletteColors == null ||
            project.Palette.PaletteColors.Length != ProjectValidator.RequiredPaletteColorsLength)
        {
            throw new InvalidOperationException("Invalid project palette.");
        }

        // Create a separate processed frame.
        var processedFrame = new ProcessedFrame();

        // Copy the original rectangles.
        foreach (var command in sourceFrame.Commands)
        {
            ArgumentNullException.ThrowIfNull(command);

            switch (command)
            {
                case RectangleData rectangle:
                    ValidateRectangle(rectangle);

                    processedFrame.Commands.Add(new RectangleData
                    {
                        X = rectangle.X,
                        Y = rectangle.Y,
                        Width = rectangle.Width,
                        Height = rectangle.Height,
                        ColorIndex = rectangle.ColorIndex
                    });
                    break;

                case SpriteData sprite:
                    SpriteData? clippedSprite = ClipSprite(sprite, project);

                    if (clippedSprite != null)
                        processedFrame.Commands.Add(clippedSprite);

                    break;

                default:
                    throw new NotSupportedException(
                        $"Unsupported drawing command type: {command.GetType().Name}."
                    );
            }
        }

        return processedFrame;
    }

    private static void ValidateRectangle(RectangleData rectangle)
    {
        if (rectangle.Width < ProjectValidator.MinimumRectangleWidth ||
            rectangle.Height < ProjectValidator.MinimumRectangleHeight)
        {
            throw new InvalidOperationException("Invalid rectangle dimensions.");
        }

        if (rectangle.ColorIndex < 0 ||
            rectangle.ColorIndex >= ProjectValidator.RequiredPaletteColorsLength)
        {
            throw new InvalidOperationException("Invalid rectangle color index.");
        }
    }

    // Clips and validates a sprite
    private static SpriteData? ClipSprite(SpriteData sprite, Project project)
    {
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

        // Calculate the requested crop boundaries.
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

        // The crop does not overlap the image.
        if (right <= left || bottom <= top)
            return null;

        // Calculate how much was removed from the left and top.
        int offsetX = (int)(left - sprite.SourceX);
        int offsetY = (int)(top - sprite.SourceY);

        return new SpriteData
        {
            AssetId = sprite.AssetId,

            X = checked(sprite.X + offsetX),
            Y = checked(sprite.Y + offsetY),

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

            AlphaThreshold = sprite.AlphaThreshold
        };
    }
}
