
using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Creates timeline audio clips from audio assets.
/// </summary>
public static class TimelineAudioClipFactory
{
    /// <summary>
    /// Creates a timeline audio clip using the full duration of an audio asset.
    /// </summary>
    public static TimelineAudioClip Create(
        AudioAsset audioAsset,
        TimelineTrack audioTrack,
        int startFrame,
        Project project)
    {
        ArgumentNullException.ThrowIfNull(audioAsset);
        ArgumentNullException.ThrowIfNull(audioTrack);
        ArgumentNullException.ThrowIfNull(project);

        if (audioTrack.Type != TimelineTrackType.Audio)
        {
            throw new ArgumentException(
                "The specified track must be an audio track.",
                nameof(audioTrack)
            );
        }

        if (startFrame < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startFrame),
                "The start frame cannot be negative."
            );
        }

        int durationFrames = AudioDurationConverter.ToFrames(
            audioAsset.Duration,
            project.FramesPerSecond
        );

        return new TimelineAudioClip
        {
            AudioAssetId = audioAsset.Id,
            TrackId = audioTrack.Id,
            StartFrame = startFrame,
            DurationFrames = durationFrames
        };
    }
}
