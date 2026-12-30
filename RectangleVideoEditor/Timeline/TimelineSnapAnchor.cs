
namespace RectangleVideoEditor.Timeline;

/// <summary>
/// Represents a timeline frame that can attract snapping elements.
/// </summary>
public class TimelineSnapAnchor
{
    /// <summary>
    /// The timeline frame occupied by this anchor.
    /// </summary>
    public int Frame { get; }

    /// <summary>
    /// The kind of timeline element represented by this anchor.
    /// </summary>
    public TimelineSnapAnchorType Type { get; }

    /// <summary>
    /// The object that produced this anchor, if applicable.
    /// </summary>
    public object? Source { get; }

    public TimelineSnapAnchor(
        int frame,
        TimelineSnapAnchorType type,
        object? source = null)
    {
        Frame = frame;
        Type = type;
        Source = source;
    }
}
