
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Timeline;

/// <summary>
/// Stores the current snapping settings and visual snap target.
/// </summary>
public class TimelineSnappingState : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isEnabled;

    /// <summary>
    /// Whether timeline snapping is currently enabled.
    /// </summary>
    public bool IsEnabled
    {
        get => _isEnabled;

        set
        {
            if (_isEnabled == value)
                return;

            _isEnabled = value;

            OnPropertyChanged();

            // A disabled snapping mode cannot retain an active target.
            if (!_isEnabled)
                ActiveSnapAnchor = null;
        }
    }

    private TimelineSnapAnchor? _activeSnapAnchor;

    /// <summary>
    /// The anchor currently attracting a dragged timeline element.
    /// Null when no snap target is active.
    /// </summary>
    public TimelineSnapAnchor? ActiveSnapAnchor
    {
        get => _activeSnapAnchor;

        private set
        {
            if (_activeSnapAnchor == value)
                return;

            _activeSnapAnchor = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Updates the currently active snap target.
    /// </summary>
    public void SetActiveSnapAnchor(TimelineSnapAnchor? anchor)
    {
        ActiveSnapAnchor = anchor;
    }

    /// <summary>
    /// Collects all currently available snap anchors from the project.
    /// </summary>
    public IReadOnlyList<TimelineSnapAnchor> GetAnchors(
        Project project,
        TimelineViewportState timelineViewport)
    {
        var anchors = new List<TimelineSnapAnchor>();

        // Timeline cursor.
        anchors.Add(
            new TimelineSnapAnchor(
                timelineViewport.TimelineCursorFrame,
                TimelineSnapAnchorType.Cursor,
                timelineViewport
            )
        );

        // Timeline markers.
        foreach (TimelineMarker marker in project.TimelineMarkers)
        {
            anchors.Add(
                new TimelineSnapAnchor(
                    marker.Frame,
                    TimelineSnapAnchorType.Marker,
                    marker
                )
            );
        }

        // Audio clip boundaries.
        foreach (TimelineAudioClip clip in project.TimelineAudioClips)
        {
            anchors.Add(
                new TimelineSnapAnchor(
                    clip.StartFrame,
                    TimelineSnapAnchorType.ClipStart,
                    clip
                )
            );

            anchors.Add(
                new TimelineSnapAnchor(
                    clip.StartFrame + clip.DurationFrames,
                    TimelineSnapAnchorType.ClipEnd,
                    clip
                )
            );
        }

        // Effect clip boundaries.
        foreach (TimelineEffect effect in project.TimelineEffects)
        {
            anchors.Add(
                new TimelineSnapAnchor(
                    effect.StartFrame,
                    TimelineSnapAnchorType.ClipStart,
                    effect
                )
            );

            anchors.Add(
                new TimelineSnapAnchor(
                    effect.StartFrame + effect.DurationFrames,
                    TimelineSnapAnchorType.ClipEnd,
                    effect
                )
            );
        }

        return anchors;
    }

    /// <summary>
    /// Finds the best snap target among one or more moving timeline frames.
    /// Moving frames are evaluated in the order they are provided.
    /// </summary>
    /// <param name="movingFrames">
    /// The timeline frames being evaluated, in priority order.
    /// </param>
    /// <param name="anchors">
    /// The available timeline snap anchors.
    /// </param>
    /// <param name="pixelsPerFrame">
    /// The current horizontal timeline scale.
    /// </param>
    /// <param name="isAnchorEligible">
    /// Optional filter that determines which anchors may be used.
    /// </param>
    /// <param name="frameOffset">
    /// The frame offset required to align the winning moving frame
    /// with its snap anchor.
    /// </param>
    /// <param name="activeAnchor">
    /// The anchor selected by the calculation.
    /// </param>
    /// <returns>
    /// True if an eligible anchor was found within the snapping range.
    /// </returns>
    public bool TryFindSnap(
        IReadOnlyList<int> movingFrames,
        IReadOnlyList<TimelineSnapAnchor> anchors,
        double pixelsPerFrame,
        Func<TimelineSnapAnchor, bool>? isAnchorEligible,
        out int frameOffset,
        out TimelineSnapAnchor? activeAnchor)
    {
        frameOffset = 0;
        activeAnchor = null;

        if (!IsEnabled
            || movingFrames.Count == 0
            || anchors.Count == 0
            || pixelsPerFrame <= 0)
        {
            return false;
        }

        double bestDistancePixels = double.MaxValue;

        // Moving frames are deliberately evaluated in their supplied order.
        // Equal-distance results therefore favour the earlier moving frame.
        foreach (int movingFrame in movingFrames)
        {
            foreach (TimelineSnapAnchor anchor in anchors)
            {
                if (isAnchorEligible != null
                    && !isAnchorEligible(anchor))
                {
                    continue;
                }

                double distancePixels =
                    Math.Abs(anchor.Frame - movingFrame) * pixelsPerFrame;

                if (distancePixels > TimelineSettings.SnapRangePixels)
                    continue;

                // Strict comparison preserves the first result when distances
                // are equal, giving deterministic priority to earlier candidates.
                if (distancePixels >= bestDistancePixels)
                    continue;

                bestDistancePixels = distancePixels;
                frameOffset = anchor.Frame - movingFrame;
                activeAnchor = anchor;
            }
        }

        return activeAnchor != null;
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
