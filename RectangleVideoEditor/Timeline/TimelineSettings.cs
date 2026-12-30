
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
    /// The height of the timeline marker lane.
    /// </summary>
    public const double MarkerLaneHeight = 24.0;

    /// <summary>
    /// The height of an individual timeline track.
    /// </summary>
    public const double TrackHeight = 28.0;

    /// <summary>
    /// The width of the area at each clip edge used to initiate resizing.
    /// </summary>
    public const double ClipResizeEdgeWidth = 6.0;

    /// <summary>
    /// The margin, in pixels, between the furthest timeline boundary
    /// and the right edge of the workspace when fully zoomed out.
    /// </summary>
    public const double MinimumZoomOutMarginPixels = 10.0;

    /// <summary>
    /// The zoom multiplier applied for each mouse wheel step.
    /// </summary>
    public const double ZoomFactorPerWheelStep = 1.1;

    /// <summary>
    /// The maximum pixel distance at which a timeline element can snap.
    /// </summary>
    public const double SnapRangePixels = 10.0;
}
