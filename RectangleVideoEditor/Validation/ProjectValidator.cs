using System.Collections.Generic;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Validation;

internal class ProjectValidator
{
    public const int MinimumProjectWidth = 1;
    public const int MinimumProjectHeight = 1;
    public const int RequiredPaletteColorsLength = 4;
    public const int MinimumRectangleWidth = 1;
    public const int MinimumRectangleHeight = 1;
    public const int MinimumSpriteWidth = 1;
    public const int MaximumSpriteWidth = 32;
    public const int MinimumSpriteHeight = 1;
    public const int MaximumSpriteHeight = 32;
    public const int MinimumFramesPerSecond = 1;
    
    // The limits of rectangles per frame and sprites per frame
    // are only enforced for ProcessedFrame objects. Source
    // frames are still allowed to break these limits.
    public const int MaximumRectanglesPerFrame = 512;
    public const int MaximumSpritesPerFrame = 8;

    public List<string> Validate(Project project)
    {
        var errors = new List<string>();

        // Validate project dimensions
        if (project.Width < MinimumProjectWidth)
            errors.Add("Project width must be greater than zero.");

        if (project.Height < MinimumProjectHeight)
            errors.Add("Project height must be greater than zero.");

        // Validate frame rate
        if (project.FramesPerSecond < MinimumFramesPerSecond)
        {
            errors.Add("Project frame rate must be greater than zero.");
        }

        // Validate palette
        if (project.Palette == null)
        {
            errors.Add("Project palette cannot be null.");
        }
        else if (project.Palette.PaletteColors == null ||
                project.Palette.PaletteColors.Length != RequiredPaletteColorsLength)
        {
            errors.Add("Project palette must contain exactly 4 colors.");
        }

        // Validate frames
        for (int frameIndex = 0; frameIndex < project.Frames.Count; frameIndex++)
        {
            var frame = project.Frames[frameIndex];

            if (frame == null)
            {
                errors.Add($"Frame {frameIndex} is null.");
                continue;
            }

            // Validate drawing commands
            for (int commandIndex = 0;
                 commandIndex < frame.Commands.Count;
                 commandIndex++)
            {
                var command = frame.Commands[commandIndex];

                if (command == null)
                {
                    errors.Add(
                        $"Drawing command {commandIndex} in frame {frameIndex} is null."
                    );
                    continue;
                }

                switch (command)
                {
                    case RectangleData rectangle:
                        ValidateRectangle(
                            rectangle,
                            frameIndex,
                            commandIndex,
                            errors
                        );
                        break;

                    case SpriteData sprite:
                        ValidateSprite(
                            sprite,
                            project,
                            frameIndex,
                            commandIndex,
                            errors
                        );
                        break;

                    default:
                        errors.Add(
                            $"Frame {frameIndex} contains an unsupported drawing command type: {command.GetType().Name}."
                        );
                        break;
                }
            }
        }

        return errors;
    }

    private static void ValidateRectangle(
        RectangleData rectangle,
        int frameIndex,
        int commandIndex,
        List<string> errors)
    {
        if (rectangle.Width < MinimumRectangleWidth ||
            rectangle.Height < MinimumRectangleHeight)
        {
            errors.Add(
                $"Rectangle command {commandIndex} in frame {frameIndex} has invalid dimensions."
            );
        }

        if (rectangle.ColorIndex < 0 ||
            rectangle.ColorIndex >= RequiredPaletteColorsLength)
        {
            errors.Add(
                $"Rectangle command {commandIndex} in frame {frameIndex} has an invalid color index."
            );
        }
    }
    private static void ValidateSprite(
            SpriteData sprite,
            Project project,
            int frameIndex,
            int commandIndex,
            List<string> errors)
    {
        if (sprite.Width < MinimumSpriteWidth ||
            sprite.Width > MaximumSpriteWidth ||
            sprite.Height < MinimumSpriteHeight ||
            sprite.Height > MaximumSpriteHeight)
        {
            errors.Add(
                $"Sprite command {commandIndex} in frame {frameIndex} has invalid dimensions."
            );
        }

        SpriteAsset? asset = project.SpriteAssets.Find(
            candidate => candidate.Id == sprite.AssetId
        );

        if (asset == null)
        {
            errors.Add(
                $"Sprite command {commandIndex} in frame {frameIndex} references a missing sprite asset."
            );
            return;
        }

        if (sprite.SourceX < 0 ||
            sprite.SourceY < 0 ||
            sprite.SourceX + sprite.Width > asset.PixelWidth ||
            sprite.SourceY + sprite.Height > asset.PixelHeight)
        {
            errors.Add(
                $"Sprite command {commandIndex} in frame {frameIndex} has a source region outside its asset boundaries."
            );
        }
    }
}