using System;
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores an interval in the video where to play a given effect script.
/// </summary>
public class TimelineEffect
{
    // Uniquely identifies this particular timeline placement
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// ID of the timeline track containing this effect.
    /// </summary>
    public Guid TrackId { get; set; }

    /// <summary>
    /// ID of the ScriptPack containing this effect.
    /// </summary>
    public Guid PackId { get; set; }

    /// <summary>
    /// Exact version of the ScriptPack containing this effect.
    /// </summary>
    public string PackVersion { get; set; } = string.Empty;

    /// <summary>
    /// Relative path of the effect script inside the ScriptPack's Effects directory.
    /// Uses forward slashes.
    /// </summary>
    public string EffectScriptPath { get; set; } = string.Empty;

    // The frame where the effect begins.
    public int StartFrame { get; set; }

    // How many frames the effect lasts.
    public int DurationFrames { get; set; }

    // Additional parameters to pass to the effect script
    public Dictionary<string, double> Parameters { get; set; } = new();

    /// <summary>
    /// Stores the instances of all parameters declared by this effect.
    /// The dictionary key is the parameter identifier declared in metadata.
    /// </summary>
    public Dictionary<string, EffectParameterInstance> ParameterInstances
        { get; set; } = new();

    /// <summary>
    /// Stores the hitbox belonging to this particular effect instance.
    /// </summary>
    public Hitbox Hitbox { get; set; } = new();

    // Maps each declared asset slot to its assigned project asset ID.
    // A missing key means that the slot has no assigned asset.
    public Dictionary<string, Guid> AssetAssignments { get; set; } = new();
}