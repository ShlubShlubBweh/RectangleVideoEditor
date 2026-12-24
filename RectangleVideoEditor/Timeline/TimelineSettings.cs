
namespace RectangleVideoEditor.Timeline;

/// <summary>
/// Contains configuration values for the timeline.
/// </summary>
public static class TimelineSettings
{
    /// <summary>
    /// The timeline's horizontal scale before applying zoom.
    /// </summary>
    public const double BasePixelsPerSecond = 100.0;

    /// <summary>
    /// The height of the timeline's time ruler.
    /// </summary>
    public const double RulerHeight = 28.0;

    /// <summary>
    /// The height of an individual timeline track.
    /// </summary>
    public const double TrackHeight = 28.0;

    /// <summary>
    /// The width of the area at each clip edge used to initiate resizing.
    /// </summary>
    public const double ClipResizeEdgeWidth = 6.0;
}
