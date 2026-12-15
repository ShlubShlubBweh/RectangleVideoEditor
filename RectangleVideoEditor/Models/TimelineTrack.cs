using System;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a track in the project timeline.
/// </summary>
public class TimelineTrack
{
    /// <summary>
    /// Uniquely identifies this track.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The name displayed in the timeline.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Defines the kind of content this track can contain.
    /// </summary>
    public TimelineTrackType Type { get; set; }
}