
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

    /// <summary>
    /// Records whether a project reset still needs to calculate its initial zoom because the workspace width wasn't available yet.
    /// </summary>
    private bool _fitToViewportWhenAvailable;

    private int _timelineCursorFrame = 15;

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
            OnPropertyChanged(nameof(TimelineCursorViewportPixelPosition));
            OnPropertyChanged(nameof(TimelineCursorHeadLeftPixelPosition));
        }
    }

    /// <summary>
    /// The cursor's horizontal position inside the visible timeline workspace,
    /// measured in pixels.
    /// </summary>
    public double TimelineCursorViewportPixelPosition
    {
        get =>
            TimelineCursorFrame * PixelsPerFrame
            - HorizontalScrollOffsetPixels;
    }

    /// <summary>
    /// Used for centering the cursor head on the right frame.
    /// Assumes that the head is 12 pixels wide.
    /// </summary>
    public double TimelineCursorHeadLeftPixelPosition
    {
        get => TimelineCursorViewportPixelPosition - 6.0;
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
            OnPropertyChanged(nameof(TimelineCursorViewportPixelPosition));
            OnPropertyChanged(nameof(TimelineCursorHeadLeftPixelPosition));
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
            OnPropertyChanged(nameof(TimelineCursorViewportPixelPosition));
            OnPropertyChanged(nameof(TimelineCursorHeadLeftPixelPosition));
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
            OnPropertyChanged(nameof(VerticalContentTranslationPixels));
        }
    }

    /// <summary>
    /// The vertical translation applied to timeline track content,
    /// measured in pixels.
    /// </summary>
    public double VerticalContentTranslationPixels
    {
        get => -VerticalScrollOffsetPixels;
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

    private double _viewportHeightPixels;

    /// <summary>
    /// The visible height of the timeline tracks, measured in pixels.
    /// Excludes the fixed time ruler.
    /// </summary>
    public double ViewportHeightPixels
    {
        get => _viewportHeightPixels;

        private set
        {
            if (_viewportHeightPixels == value)
                return;

            _viewportHeightPixels = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(MaximumVerticalScrollOffsetPixels));
        }
    }

    private int _timelineTrackCount;

    /// <summary>
    /// The number of tracks currently displayed in the timeline.
    /// </summary>
    public int TimelineTrackCount
    {
        get => _timelineTrackCount;

        private set
        {
            if (_timelineTrackCount == value)
                return;

            _timelineTrackCount = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(ContentHeightPixels));
            OnPropertyChanged(nameof(MaximumVerticalScrollOffsetPixels));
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
    /// The total height of all timeline tracks, measured in pixels.
    /// </summary>
    public double ContentHeightPixels
    {
        get => TimelineTrackCount * TimelineSettings.TrackHeight;
    }

    /// <summary>
    /// The greatest permitted vertical scroll offset, measured in pixels.
    /// </summary>
    public double MaximumVerticalScrollOffsetPixels
    {
        get => Math.Max(
            0,
            ContentHeightPixels - ViewportHeightPixels
        );
    }

    /// <summary>
    /// Updates the visible width of the timeline workspace.
    /// </summary>
    public void UpdateViewportWidth(double viewportWidthPixels)
    {
        ViewportWidthPixels = Math.Max(0, viewportWidthPixels);

        // The workspace may not have had a valid width when the project
        // was initialized. Fit the timeline as soon as one becomes available.
        if (_fitToViewportWhenAvailable
            && ViewportWidthPixels > TimelineSettings.MinimumZoomOutMarginPixels)
        {
            FitTimelineToViewport();
            _fitToViewportWhenAvailable = false;
        }

        // Keep the current scroll position inside the new scrollable range.
        HorizontalScrollOffsetPixels = Math.Min(
            HorizontalScrollOffsetPixels,
            MaximumHorizontalScrollOffsetPixels
        );
    }

    /// <summary>
    /// Sets the horizontal zoom so the entire timeline fits inside
    /// the visible workspace, leaving the configured right margin.
    /// </summary>
    private void FitTimelineToViewport()
    {
        if (ViewportWidthPixels
            <= TimelineSettings.MinimumZoomOutMarginPixels)
        {
            return;
        }

        if (MaximumTimelineFrame <= 0)
            return;

        PixelsPerFrame =
            (ViewportWidthPixels - TimelineSettings.MinimumZoomOutMarginPixels)
            / MaximumTimelineFrame;

        HorizontalScrollOffsetPixels = 0;
    }

    /// <summary>
    /// Updates the visible height of the timeline tracks.
    /// </summary>
    public void UpdateVerticalViewportHeight(double viewportHeightPixels)
    {
        ViewportHeightPixels = Math.Max(0, viewportHeightPixels);

        // Keep the current scroll position inside the new scrollable range.
        VerticalScrollOffsetPixels = Math.Min(
            VerticalScrollOffsetPixels,
            MaximumVerticalScrollOffsetPixels
        );
    }

    /// <summary>
    /// Updates the number of timeline tracks.
    /// </summary>
    public void UpdateTimelineTrackCount(int trackCount)
    {
        TimelineTrackCount = Math.Max(0, trackCount);

        // Keep the current scroll position inside the new scrollable range.
        VerticalScrollOffsetPixels = Math.Min(
            VerticalScrollOffsetPixels,
            MaximumVerticalScrollOffsetPixels
        );
    }

    /// <summary>
    /// Resets the viewport state for a newly opened project.
    /// </summary>
    public void ResetForProject(Project project)
    {
        // Set a temporary default scale.
        // The actual initial zoom will be calculated after the
        // maximum timeline frame has been determined.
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

        foreach (TimelineMarker marker in project.TimelineMarkers)
        {
            RegisterTimelineFrame(marker.Frame);
        }

        OnPropertyChanged(nameof(MaximumTimelineFrame));
        OnPropertyChanged(nameof(ContentWidthPixels));
        OnPropertyChanged(nameof(MaximumHorizontalScrollOffsetPixels));

        // Calculate the initial zoom using the final timeline boundary.
        if (ViewportWidthPixels
            > TimelineSettings.MinimumZoomOutMarginPixels)
        {
            FitTimelineToViewport();
            _fitToViewportWhenAvailable = false;
        }
        else
        {
            // The workspace width isn't available yet.
            // UpdateViewportWidth() will perform the calculation later.
            _fitToViewportWhenAvailable = true;
        }
    }

    /// <summary>
    /// Updates the maximum timeline boundary when content
    /// reaches a later frame.
    /// </summary>
    public void RegisterTimelineFrame(int frame)
    {
        if (frame <= MaximumTimelineFrame)
            return;

        MaximumTimelineFrame = frame;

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
        RegisterTimelineFrame(clipEndFrame);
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

        // The desired horizontal position of the timeline cursor
        // is the center of the visible workspace.
        double cursorViewportPosition = viewportWidth / 2.0;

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

        // Keep the scroll offset inside the new scrollable range.
        // Zooming out can reduce the maximum permitted offset.
        HorizontalScrollOffsetPixels = Math.Clamp(
            newHorizontalScrollOffset,
            0,
            MaximumHorizontalScrollOffsetPixels
        );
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
