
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
    public const int DefaultMaximumTimelineFrame = 60;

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

            OnPropertyChanged(nameof(ContentWidthPixels));
            OnPropertyChanged(nameof(MaximumHorizontalScrollOffsetPixels));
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

    private double _viewportWidthPixels;

    /// <summary>
    /// The visible width of the timeline workspace, measured in pixels.
    /// </summary>
    public double ViewportWidthPixels
    {
        get => _viewportWidthPixels;

        private set
        {
            if (_viewportWidthPixels == value)
                return;

            _viewportWidthPixels = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(ContentWidthPixels));
            OnPropertyChanged(nameof(MaximumHorizontalScrollOffsetPixels));
        }
    }

    /// <summary>
    /// The total horizontal width of the timeline content, measured in pixels.
    /// </summary>
    public double ContentWidthPixels
    {
        get
        {
            if (ViewportWidthPixels <= 0)
                return 0;

            double timelineWidth =
                MaximumTimelineFrame * PixelsPerFrame
                + TimelineSettings.MinimumZoomOutMarginPixels;

            return Math.Max(ViewportWidthPixels, timelineWidth);
        }
    }

    /// <summary>
    /// The greatest permitted horizontal scroll offset, measured in pixels.
    /// </summary>
    public double MaximumHorizontalScrollOffsetPixels
    {
        get => Math.Max(
            0,
            ContentWidthPixels - ViewportWidthPixels
        );
    }

    /// <summary>
    /// Updates the visible width of the timeline workspace.
    /// </summary>
    public void UpdateViewportWidth(double viewportWidthPixels)
    {
        ViewportWidthPixels = Math.Max(0, viewportWidthPixels);

        // Keep the current scroll position inside the new scrollable range.
        HorizontalScrollOffsetPixels = Math.Min(
            HorizontalScrollOffsetPixels,
            MaximumHorizontalScrollOffsetPixels
        );
    }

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
        OnPropertyChanged(nameof(ContentWidthPixels));
        OnPropertyChanged(nameof(MaximumHorizontalScrollOffsetPixels));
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

        OnPropertyChanged(nameof(ContentWidthPixels));
        OnPropertyChanged(nameof(MaximumHorizontalScrollOffsetPixels));
    }

    /// <summary>
    /// Changes the horizontal zoom while keeping the timeline cursor
    /// at the same horizontal viewport position.
    /// </summary>
    public void ZoomAtCursor(
        double viewportWidth,
        double zoomFactor)
    {
        if (viewportWidth <= TimelineSettings.MinimumZoomOutMarginPixels)
            return;

        if (PixelsPerFrame <= 0 || zoomFactor <= 0)
            return;

        if (MaximumTimelineFrame <= 0)
            return;

        // Remember the cursor's current horizontal position in the viewport.
        double cursorViewportPosition =
            GetContentPixelPositionForFrame(TimelineCursorFrame)
            - HorizontalScrollOffsetPixels;

        // Calculate the minimum allowed scale.
        // The furthest timeline boundary must remain at least 10 pixels
        // away from the right edge of the workspace.
        double minimumPixelsPerFrame =
            (viewportWidth - TimelineSettings.MinimumZoomOutMarginPixels)
            / MaximumTimelineFrame;

        // Calculate the requested new scale.
        double newPixelsPerFrame = Math.Max(
            PixelsPerFrame * zoomFactor,
            minimumPixelsPerFrame
        );

        // Calculate the scroll offset needed to preserve the cursor position.
        double newHorizontalScrollOffset =
            TimelineCursorFrame * newPixelsPerFrame
                - cursorViewportPosition;

        // The timeline cannot scroll to a position before frame 0.
        newHorizontalScrollOffset = Math.Max(
            0,
            newHorizontalScrollOffset
        );

        PixelsPerFrame = newPixelsPerFrame;
        HorizontalScrollOffsetPixels = newHorizontalScrollOffset;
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
