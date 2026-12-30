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

    public string Name => Marker.Name;

    private bool _isEditing;

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (_isEditing == value)
                return;

            _isEditing = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ZIndex));
        }
    }

    private string _editName = string.Empty;

    public string EditName
    {
        get => _editName;
        set
        {
            if (_editName == value)
                return;

            _editName = value;
            OnPropertyChanged();
        }
    }

    // Used to render the marker on top of all other markers if it
    // is being edited.
    public int ZIndex => IsEditing ? 1 : 0;

    /// <summary>
    /// Begins editing the marker's name.
    /// </summary>
    public void BeginRename()
    {
        EditName = Marker.Name;
        IsEditing = true;
    }

    /// <summary>
    /// Confirms the edited marker name.
    /// </summary>
    public void ConfirmRename()
    {
        // Keep the previous name if the edited name is empty.
        if (string.IsNullOrWhiteSpace(EditName))
        {
            CancelRename();
            return;
        }

        Marker.Name = EditName.Trim();

        OnPropertyChanged(nameof(Name));

        IsEditing = false;
    }

    /// <summary>
    /// Cancels the edit and restores the previous name.
    /// </summary>
    public void CancelRename()
    {
        EditName = Marker.Name;
        IsEditing = false;
    }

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
    /// The maximum width available while editing the marker's name.
    /// This ignores other markers and only respects the lane's right edge.
    /// </summary>
    public double EditingLabelWidth =>
        Math.Max(
            0,
            _timelineViewport.ViewportWidthPixels
            - ViewportPosition
            - MarkerHeadWidth
            - LabelSpacing
        );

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