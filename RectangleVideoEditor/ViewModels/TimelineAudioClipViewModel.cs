
using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one audio clip on the timeline.
/// </summary>
public class TimelineAudioClipViewModel
{
    public TimelineAudioClip Clip { get; }

    public string DisplayName { get; }

    public string DisplayDuration { get; }

    public string DisplayText => $"{DisplayName} ({DisplayDuration})";

    public double Width { get; }

    public TimelineAudioClipViewModel(
    TimelineAudioClip clip,
    AudioAsset audioAsset,
    int framesPerSecond)
    {
        Clip = clip;
        DisplayName = audioAsset.Name;

        double durationInSeconds =
            clip.DurationFrames / (double)framesPerSecond;

        Width = durationInSeconds * 100.0;

        TimeSpan duration = TimeSpan.FromSeconds(durationInSeconds);

        DisplayDuration = duration.ToString(@"mm\:ss");
    }
}
