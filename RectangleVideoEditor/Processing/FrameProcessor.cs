using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;
using RectangleVideoEditor.Services;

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
                    SpriteData? clippedSprite =
                        SpriteAssetClipper.ClipToAsset(sprite, project);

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
}
