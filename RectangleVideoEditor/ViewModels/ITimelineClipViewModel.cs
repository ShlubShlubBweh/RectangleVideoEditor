namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Represents a selectable clip displayed on the timeline.
/// </summary>
public interface ITimelineClipViewModel
{
    bool IsSelected { get; set; }

    bool IsPrimarySelected { get; set; }
}