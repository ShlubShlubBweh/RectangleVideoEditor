using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the data of a video project.
/// </summary>
public class Project
{
    public ProjectPaths? Paths { get; set; }

    // The width of the video output.
    public int Width { get; set; } = 256;
    // The height of the video output.
    public int Height { get; set; } = 192;
    // The refresh rate of the video output.
    public int FramesPerSecond { get; set; } = 30;

    // The rectangle palette for this project.
    public ProjectPalette Palette { get; set; } = new();

    // The set of FrameData objects that make the video output.
    public List<FrameData> Frames { get; set; } = new();

    // All tracks belonging to this project's timeline.
    public List<TimelineTrack> Tracks { get; set; } = new();

    // All instances of effect scripts placed on the timeline.
    public List<TimelineEffect> TimelineEffects { get; set; } = new();

    public List<SpriteAsset> SpriteAssets { get; set; } = new();
}