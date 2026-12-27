
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Timeline;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one audio clip on the timeline.
/// </summary>
public class TimelineAudioClipViewModel :
    INotifyPropertyChanged,
    ITimelineClipViewModel
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public TimelineAudioClip Clip { get; }

    private readonly int _framesPerSecond;

    private readonly TimelineViewportState _timelineViewport;

    // The name of the clip.
    public string DisplayName { get; }

    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;

        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    private bool _isPrimarySelected;

    public bool IsPrimarySelected
    {
        get => _isPrimarySelected;

        set
        {
            if (_isPrimarySelected == value)
                return;

            _isPrimarySelected = value;
            OnPropertyChanged();
        }
    }

    // The clip's formatted duration.
    public string DisplayDuration
    {
        get
        {
            double durationInSeconds =
                DurationFrames / (double)_framesPerSecond;

            TimeSpan duration = TimeSpan.FromSeconds(durationInSeconds);

            return duration.ToString(@"mm\:ss");
        }
    }

    // Display text shown inside the clip.
    public string DisplayText => $"{DisplayName} ({DisplayDuration})";

    // The clip's horizontal position in timeline content pixels.
    public double Left =>
        _timelineViewport.GetContentPixelPositionForFrame(StartFrame)
            - _timelineViewport.HorizontalScrollOffsetPixels;

    // The clip's width in pixels.
    public double Width =>
        _timelineViewport.GetPixelLengthForFrames(DurationFrames);

    public int StartFrame
    {
        get => Clip.StartFrame;

        set
        {
            if (value < 0 || Clip.StartFrame == value)
                return;

            Clip.StartFrame = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Left));
        }
    }

    public int DurationFrames
    {
        get => Clip.DurationFrames;

        set
        {
            if (value < 1 || Clip.DurationFrames == value)
                return;

            Clip.DurationFrames = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Width));
            OnPropertyChanged(nameof(DisplayDuration));
            OnPropertyChanged(nameof(DisplayText));
        }
    }

    public TimelineAudioClipViewModel(
    TimelineAudioClip clip,
    AudioAsset audioAsset,
    int framesPerSecond,
    TimelineViewportState timelineViewport)
    {
        Clip = clip;
        DisplayName = audioAsset.Name;
        _framesPerSecond = framesPerSecond;
        _timelineViewport = timelineViewport;

        _timelineViewport.PropertyChanged +=
            OnTimelineViewportPropertyChanged;
    }

    private void OnTimelineViewportPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimelineViewportState.PixelsPerFrame))
        {
            OnPropertyChanged(nameof(Left));
            OnPropertyChanged(nameof(Width));
        }

        if (e.PropertyName == nameof(TimelineViewportState.HorizontalScrollOffsetPixels))
        {
            OnPropertyChanged(nameof(Left));
        }
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}
