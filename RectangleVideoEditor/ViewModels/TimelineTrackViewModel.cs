
using System.Collections.ObjectModel;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one timeline track.
/// </summary>
public class TimelineTrackViewModel
{
    public TimelineTrack Track { get; }

    public ObservableCollection<TimelineAudioClipViewModel> AudioClips { get; }
        = new();

    public TimelineTrackViewModel(TimelineTrack track)
    {
        Track = track;
    }
}
