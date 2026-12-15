using System;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents an audio clip placed on the project timeline.
/// </summary>
public class TimelineAudioClip
{
    /// <summary>
    /// Uniquely identifies this timeline clip.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// ID of the audio track containing this clip.
    /// </summary>
    public Guid TrackId { get; set; }

    /// <summary>
    /// ID of the audio asset used by this clip.
    /// </summary>
    public Guid AudioAssetId { get; set; }

    /// <summary>
    /// The frame where the clip begins on the timeline.
    /// </summary>
    public int StartFrame { get; set; }

    /// <summary>
    /// How many frames the clip occupies on the timeline.
    /// </summary>
    public int DurationFrames { get; set; }
}