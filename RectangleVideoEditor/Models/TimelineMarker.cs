
using System;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a named marker at a specific position in the timeline.
/// </summary>
public class TimelineMarker
{
    /// <summary>
    /// Uniquely identifies this marker.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The name displayed beside the marker head.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The timeline frame where the marker is positioned.
    /// </summary>
    public int Frame { get; set; }

    /// <summary>
    /// Determines the drawing order of this marker.
    /// Higher values are drawn later, on top of earlier markers.
    /// </summary>
    public long CreationOrder { get; set; }
}
