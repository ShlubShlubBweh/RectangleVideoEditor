using System;
using System.Collections.Generic;
using System.Drawing;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Rendering;

public class FrameRenderer
{
    private readonly SpriteRenderer _spriteRenderer = new();

    // Keep references to generated bitmaps so they can be disposed later.
    private readonly List<WriteableBitmap> _spriteBitmaps = new();

    // Doesn't explicitly implement clipping the parts of rectangles/sprites that extend beyond the video canvas.
    // Such clipping should be done by the preview canvas or containing control.
    //
    // Skare restrictions (512 rectangles max, 8 sprites max, etc.) are currently
    // enforced here ; ChatGPT suggested to eventually have a dedicated validation step
    // for the final processed frame, while the renderer should primarily be responsible for
    // displaying the result.
    public void Render(Canvas canvas, ProcessedFrame frame, Project project)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(project);

        // Remove cached images that no longer belong to this project.
        var allSpriteAssets = new List<SpriteAsset>(project.SpriteAssets);
            allSpriteAssets.AddRange(project.AnimationAssets);

            _spriteRenderer.RetainAssets(allSpriteAssets);

        // Remove previous visual elements.
        canvas.Children.Clear();

        // Dispose of bitmaps from the previous rendering.
        foreach (var bitmap in _spriteBitmaps)
        {
            bitmap.Dispose();
        }

        _spriteBitmaps.Clear();

        ProjectPalette palette = project.Palette;

        // Validate project palette.
        if (palette == null ||
            palette.PaletteColors == null ||
            palette.PaletteColors.Length != ProjectValidator.RequiredPaletteColorsLength)
        {
            throw new InvalidOperationException("Invalid project palette.");
        }

        // Count rectangles and sprites separately.
        int rectangleCount = 0;
        int spriteCount = 0;

        foreach (var command in frame.Commands)
        {
            switch (command)
            {
                case RectangleData:
                    rectangleCount++;
                    break;

                case SpriteData:
                    spriteCount++;
                    break;

                default:
                    throw new NotSupportedException(
                        $"Unsupported drawing command type: {command.GetType().Name}."
                    );
            }
        }

        // Validate final frame limits.
        if (rectangleCount > ProjectValidator.MaximumRectanglesPerFrame)
        {
            throw new InvalidOperationException(
                "Frame exceeds the maximum rectangle count."
            );
        }

        if (spriteCount > ProjectValidator.MaximumSpritesPerFrame)
        {
            throw new InvalidOperationException(
                "Frame exceeds the maximum sprite count."
            );
        }

        // Render drawing commands in their original order.
        foreach (var command in frame.Commands)
        {
            switch (command)
            {
                case RectangleData rectangle:
                    RenderRectangle(canvas, rectangle, palette);
                    break;

                case SpriteData sprite:
                    RenderSprite(canvas, sprite, project);
                    break;
            }
        }
    }

    private static void RenderRectangle(
        Canvas canvas,
        RectangleData rectangle,
        ProjectPalette palette)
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


        ProjectColor color =
            palette.PaletteColors[rectangle.ColorIndex];

        var shape = new Avalonia.Controls.Shapes.Rectangle
        {
            Width = rectangle.Width,
            Height = rectangle.Height,

            Fill = new SolidColorBrush(
                Avalonia.Media.Color.FromRgb(
                    color.Red,
                    color.Green,
                    color.Blue)
            )
        };

        Canvas.SetLeft(shape, rectangle.X);
        Canvas.SetTop(shape, rectangle.Y);

        canvas.Children.Add(shape);
    }

    private void RenderSprite(
        Canvas canvas,
        SpriteData sprite,
        Project project)
    {
        // Find the source asset.
        SpriteAsset? asset =
            project.SpriteAssets.Find(candidate => candidate.Id == sprite.AssetId)
            ?? project.AnimationAssets.Find(candidate => candidate.Id == sprite.AssetId);

        if (asset == null)
        {
            throw new InvalidOperationException(
                $"Could not find sprite asset with ID {sprite.AssetId}."
            );
        }

        // Generate the processed sprite bitmap.
        WriteableBitmap bitmap = _spriteRenderer.CreateBitmap(sprite, asset);

        // Keep track of the bitmap for later disposal.
        _spriteBitmaps.Add(bitmap);

        // Calculate the rotation origin's position after rotation.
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

        // Calculate the bitmap's top-left offset after the sprite's own rotation.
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

        // Position the transformed bitmap while keeping its pivot fixed.
        // Account for pixels removed by hitbox clipping.
        double imageX =
            pivotX + transformedOffsetX + sprite.OutputClipLeft;

        double imageY =
            pivotY + transformedOffsetY + sprite.OutputClipTop;

        // Create an image control using the rotated bitmap dimensions.
        var image = new Image
        {
            Source = bitmap,
            Width = bitmap.PixelSize.Width,
            Height = bitmap.PixelSize.Height,
            Stretch = Stretch.None
        };

        Canvas.SetLeft(image, imageX);
        Canvas.SetTop(image, imageY);

        canvas.Children.Add(image);
    }
}