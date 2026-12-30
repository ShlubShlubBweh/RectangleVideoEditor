using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Timeline;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the visual properties of a timeline marker.
/// </summary>
public class TimelineMarkerViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public TimelineMarker Marker { get; }

    private readonly TimelineViewportState _timelineViewport;
    private readonly IReadOnlyList<TimelineMarker> _allMarkers;

    private const double MarkerHeadWidth = 12.0;
    private const double LabelSpacing = 3.0;

    public TimelineMarkerViewModel(
        TimelineMarker marker,
        TimelineViewportState timelineViewport,
        IReadOnlyList<TimelineMarker> allMarkers)
    {
        Marker = marker;
        _timelineViewport = timelineViewport;
        _allMarkers = allMarkers;

        _timelineViewport.PropertyChanged +=
            TimelineViewport_PropertyChanged;
    }

    /// <summary>
    /// The marker's horizontal position inside the visible timeline.
    /// </summary>
    public double ViewportPosition =>
        Marker.Frame * _timelineViewport.PixelsPerFrame
        - _timelineViewport.HorizontalScrollOffsetPixels;

    public double LineHeight =>
        _timelineViewport.ViewportHeightPixels;

    /// <summary>
    /// The maximum width available for the marker's name.
    /// </summary>
    public double LabelWidth
    {
        get
        {
            double nextMarkerPosition = _allMarkers
                .Where(marker =>
                    marker.Frame > Marker.Frame
                    || (marker.Frame == Marker.Frame
                        && marker.CreationOrder > Marker.CreationOrder))
                .Select(marker =>
                    marker.Frame * _timelineViewport.PixelsPerFrame
                    - _timelineViewport.HorizontalScrollOffsetPixels)
                .DefaultIfEmpty(_timelineViewport.ViewportWidthPixels)
                .Min();

            double availableWidth =
                nextMarkerPosition
                - ViewportPosition
                - MarkerHeadWidth
                - LabelSpacing;

            double laneRemainingWidth =
                _timelineViewport.ViewportWidthPixels
                - ViewportPosition
                - MarkerHeadWidth
                - LabelSpacing;

            return Math.Max(
                0,
                Math.Min(availableWidth, laneRemainingWidth)
            );
        }
    }

    /// <summary>
    /// Updates the marker's timeline position.
    /// </summary>
    public void SetFrame(int frame)
    {
        Marker.Frame = Math.Clamp(
            frame,
            0,
            _timelineViewport.MaximumTimelineFrame
        );

        RefreshLayout();

        OnPropertyChanged(nameof(ViewportPosition));
    }

    /// <summary>
    /// Notifies the UI that the marker's available label space may have changed.
    /// </summary>
    public void RefreshLayout()
    {
        OnPropertyChanged(nameof(LabelWidth));
    }

    private void TimelineViewport_PropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimelineViewportState.PixelsPerFrame)
            || e.PropertyName == nameof(TimelineViewportState.HorizontalScrollOffsetPixels)
            || e.PropertyName == nameof(TimelineViewportState.ViewportWidthPixels))
        {
            OnPropertyChanged(nameof(ViewportPosition));
            OnPropertyChanged(nameof(LabelWidth));
        }

        if (e.PropertyName == nameof(TimelineViewportState.ViewportHeightPixels))
        {
            OnPropertyChanged(nameof(LineHeight));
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