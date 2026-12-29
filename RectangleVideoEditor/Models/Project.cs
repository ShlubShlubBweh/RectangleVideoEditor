using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the data of a video project.
/// </summary>
public class Project
{

    // Excluded from project serialization, because we can reconstruct this
    // from the project directory when loading a project.
    [JsonIgnore]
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
    public ObservableCollection<TimelineTrack> Tracks { get; set; } = new();

    // All instances of effect scripts placed on the timeline.
    public List<TimelineEffect> TimelineEffects { get; set; } = new();

    // All audio clips placed on the project's timeline.
    public ObservableCollection<TimelineAudioClip> TimelineAudioClips { get; set; } = new();

    // All images available to the project (yet to be turned into sprites).
    public List<SpriteAsset> SpriteAssets { get; set; } = new();

    // All animation assets available to the project.
    public List<AnimationAsset> AnimationAssets { get; set; } = new();

    // All markers placed on the project's timeline.
    public List<TimelineMarker> TimelineMarkers { get; set; } = new();

    // The creation order assigned to the next timeline marker.
    public long NextTimelineMarkerCreationOrder { get; set; }

    // All audio files available to the project.
    public ObservableCollection<AudioAsset> AudioAssets { get; set; } = new();
}