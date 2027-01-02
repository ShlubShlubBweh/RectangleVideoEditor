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

        // Calculate the processed bitmap's output position.
        (double imageX, double imageY) =
            SpriteRenderPositionCalculator.CalculateImagePosition(sprite);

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