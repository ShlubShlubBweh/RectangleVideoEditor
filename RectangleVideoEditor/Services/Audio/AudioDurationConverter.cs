using System;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Converts audio durations into timeline frame counts.
/// </summary>
public static class AudioDurationConverter
{
    /// <summary>
    /// Converts an audio duration into a number of timeline frames.
    /// </summary>
    public static int ToFrames(
        TimeSpan duration,
        int framesPerSecond)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration),
                "Audio duration must be greater than zero."
            );
        }

        if (framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(framesPerSecond),
                "Frame rate must be greater than zero."
            );
        }

        double frameCount = Math.Ceiling(
            duration.TotalSeconds * framesPerSecond
        );

        if (frameCount > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duration),
                "Audio duration is too long."
            );
        }

        return (int)frameCount;
    }
}