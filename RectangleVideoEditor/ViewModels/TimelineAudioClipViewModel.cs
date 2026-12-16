
using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one audio clip on the timeline.
/// </summary>
public class TimelineAudioClipViewModel
{
    public TimelineAudioClip Clip { get; }

    // The name of the clip
    public string DisplayName { get; }

    // The duration of the clip, to be used for display purposes (e.g. DisplayText)
    public string DisplayDuration { get; }

    // Display text (e.g. name withing the clip UI element)
    public string DisplayText => $"{DisplayName} ({DisplayDuration})";

    // The left of the clip rectangle, used to position the viewModel in the timeline canvas.
    public double Left { get; }

    // The width of the clip UI element (in screen pixels)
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
        
        Left = clip.StartFrame / (double)framesPerSecond * 100.0;

        Width = durationInSeconds * 100.0;

        TimeSpan duration = TimeSpan.FromSeconds(durationInSeconds);

        DisplayDuration = duration.ToString(@"mm\:ss");
    }
}
