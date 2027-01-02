using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Processing;

public class FrameCombiner
{
    /// <summary>
    /// Combines the drawing commands of multiple FrameData objects into a new frame.
    /// The order of commands in the result matches the order in which frames were provided.
    /// </summary>
    /// <param name="frames">Any number of FrameData objects</param>
    /// <returns></returns>
    public FrameData Combine(params FrameData[] frames)
    {
        ArgumentNullException.ThrowIfNull(frames);

        var combinedFrame = new FrameData();

        foreach (var frame in frames)
        {
            ArgumentNullException.ThrowIfNull(frame);

            foreach (var command in frame.Commands)
            {
                ArgumentNullException.ThrowIfNull(command);

                combinedFrame.Commands.Add(CloneCommand(command));
            }

        }

        return combinedFrame;
    }

    private static DrawCommand CloneCommand(DrawCommand command)
    {
        return command switch
        {
            RectangleData rectangle => new RectangleData
            {
                X = rectangle.X,
                Y = rectangle.Y,
                Width = rectangle.Width,
                Height = rectangle.Height,
                ColorIndex = rectangle.ColorIndex
            },

            SpriteData sprite => new SpriteData
            {
                AssetId = sprite.AssetId,

                X = sprite.X,
                Y = sprite.Y,

                SourceX = sprite.SourceX,
                SourceY = sprite.SourceY,

                Width = sprite.Width,
                Height = sprite.Height,

                Rotation = sprite.Rotation,
                OriginX = sprite.OriginX,
                OriginY = sprite.OriginY,

                HitboxHorizontalFlip = sprite.HitboxHorizontalFlip,
                HitboxVerticalFlip = sprite.HitboxVerticalFlip,
                HitboxRotation = sprite.HitboxRotation,

                OutputClipLeft = sprite.OutputClipLeft,
                OutputClipTop = sprite.OutputClipTop,
                OutputClipRight = sprite.OutputClipRight,
                OutputClipBottom = sprite.OutputClipBottom,

                AlphaThreshold = sprite.AlphaThreshold
            },

            _ => throw new NotSupportedException(
                $"Unsupported drawing command type: {command.GetType().Name}."
            )
        };
    }
}
