
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Metadata declared by a Lua effect script.
/// </summary>
public class EffectScriptMetadata
{
    /// <summary>
    /// Version of the Skare scripting API used by this effect.
    /// </summary>
    public int ApiVersion { get; set; } = 1;

    /// <summary>
    /// Assets required or optionally supported by this effect.
    /// The dictionary key is the asset slot identifier used in Lua.
    /// </summary>
    public Dictionary<string, EffectAssetSlotMetadata> AssetSlots
    { get; set; } = new();
}

/// <summary>
/// Describes an individual asset slot declared by an effect.
/// </summary>
public class EffectAssetSlotMetadata
{
    /// <summary>
    /// Human-readable name displayed by the editor.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Type of asset accepted by this slot (for example, "image" or "animation").
    /// </summary>
    public string AssetType { get; set; } = string.Empty;

    /// <summary>
    /// Whether this slot must have an asset assigned for the effect to run.
    /// </summary>
    public bool Required { get; set; }
}
