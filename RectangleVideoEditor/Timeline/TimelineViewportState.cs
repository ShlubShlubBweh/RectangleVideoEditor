
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Timeline;

/// <summary>
/// Stores the timeline's current viewport and coordinate state.
/// </summary>
public class TimelineViewportState : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// The default timeline boundary, measured in frames.
    /// </summary>
    public const int DefaultMaximumTimelineFrame = 59;

    private int _timelineCursorFrame;

    /// <summary>
    /// The timeline frame currently occupied by the playback cursor.
    /// This is initially frame 0 and will later be connected to playback.
    /// </summary>
    public int TimelineCursorFrame
    {
        get => _timelineCursorFrame;

        set
        {
            // The timeline cannot have a cursor before frame 0.
            int clampedValue = Math.Max(0, value);

            if (_timelineCursorFrame == clampedValue)
                return;

            _timelineCursorFrame = clampedValue;

            OnPropertyChanged();
        }
    }

    private double _pixelsPerFrame;

    /// <summary>
    /// The current horizontal scale, measured in pixels per frame.
    /// </summary>
    public double PixelsPerFrame
    {
        get => _pixelsPerFrame;

        set
        {
            if (_pixelsPerFrame == value)
                return;

            _pixelsPerFrame = value;
            OnPropertyChanged();
        }
    }

    private double _horizontalScrollOffsetPixels;

    /// <summary>
    /// The horizontal scroll position, measured in pixels.
    /// </summary>
    public double HorizontalScrollOffsetPixels
    {
        get => _horizontalScrollOffsetPixels;

        set
        {
            if (_horizontalScrollOffsetPixels == value)
                return;

            _horizontalScrollOffsetPixels = value;
            OnPropertyChanged();
        }
    }

    private double _verticalScrollOffsetPixels;

    /// <summary>
    /// The vertical scroll position, measured in pixels.
    /// </summary>
    public double VerticalScrollOffsetPixels
    {
        get => _verticalScrollOffsetPixels;

        set
        {
            if (_verticalScrollOffsetPixels == value)
                return;

            _verticalScrollOffsetPixels = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// The furthest timeline boundary reached by a clip
    /// during the current project session, measured in frames.
    /// </summary>
    public int MaximumTimelineFrame { get; private set; } = DefaultMaximumTimelineFrame;

    /// <summary>
    /// Resets the viewport state for a newly opened project.
    /// </summary>
    public void ResetForProject(Project project)
    {
        PixelsPerFrame =
            TimelineSettings.BasePixelsPerSecond
            / project.FramesPerSecond;

        HorizontalScrollOffsetPixels = 0;
        VerticalScrollOffsetPixels = 0;

        MaximumTimelineFrame = DefaultMaximumTimelineFrame;

        foreach (TimelineAudioClip clip in project.TimelineAudioClips)
        {
            RegisterClipEndFrame(
                clip.StartFrame + clip.DurationFrames
            );
        }

        foreach (TimelineEffect effect in project.TimelineEffects)
        {
            RegisterClipEndFrame(
                effect.StartFrame + effect.DurationFrames
            );
        }

        OnPropertyChanged(nameof(MaximumTimelineFrame));
    }

    /// <summary>
    /// Updates the maximum timeline boundary when a clip
    /// reaches a later frame.
    /// </summary>
    public void RegisterClipEndFrame(int clipEndFrame)
    {
        if (clipEndFrame <= MaximumTimelineFrame)
            return;

        MaximumTimelineFrame = clipEndFrame;
        OnPropertyChanged(nameof(MaximumTimelineFrame));
    }

    /// <summary>
    /// Converts a timeline frame into its horizontal position
    /// in the timeline's content, measured in pixels.
    /// </summary>
    public double GetContentPixelPositionForFrame(int frame)
    {
        return frame * PixelsPerFrame;
    }

    /// <summary>
    /// Converts a frame count into a pixel length.
    /// </summary>
    public double GetPixelLengthForFrames(int frameCount)
    {
        return frameCount * PixelsPerFrame;
    }

    /// <summary>
    /// Converts a horizontal position inside the visible viewport
    /// into a timeline frame.
    /// </summary>
    public int GetFrameAtViewportPixelPosition(double viewportPixelPosition)
    {
        double contentPixelPosition =
            viewportPixelPosition + HorizontalScrollOffsetPixels;

        return (int)Math.Round(
            contentPixelPosition / PixelsPerFrame,
            MidpointRounding.AwayFromZero
        );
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
