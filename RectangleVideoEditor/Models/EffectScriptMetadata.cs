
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

    /// <summary>
    /// Parameters declared by this effect.
    /// The dictionary key is the parameter identifier used in Lua.
    /// </summary>
    public Dictionary<string, EffectParameterMetadata> Parameters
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

/// <summary>
/// Describes a parameter declared by an effect script.
/// </summary>
public class EffectParameterMetadata
{
    /// <summary>
    /// Human-readable name displayed by the editor.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Additional information about the parameter.
    /// </summary>
    public string Description { get; set; } = "No description.";

    /// <summary>
    /// The kind of parameter: Initial, Event, or Gradual.
    /// </summary>
    public EffectParameterType Type { get; set; }

    /// <summary>
    /// Fields belonging to this parameter.
    /// The dictionary key is the field identifier used in Lua.
    /// </summary>
    public Dictionary<string, EffectParameterFieldMetadata> Fields
    { get; set; } = new();
}

/// <summary>
/// The supported kinds of effect parameters.
/// </summary>
public enum EffectParameterType
{
    Initial,
    Event,
    Gradual
}

/// <summary>
/// Describes an individual field belonging to a parameter.
/// </summary>
public class EffectParameterFieldMetadata
{
    /// <summary>
    /// Whether the metadata explicitly declared a default value.
    /// This distinguishes an omitted default from an explicit nil default.
    /// </summary>
    public bool HasDefault { get; set; }

    /// <summary>
    /// The default value of this field.
    /// Can be null when the declared default is Lua nil.
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Whether this is the interpolated field of a Gradual parameter.
    /// </summary>
    public bool IsGradual { get; set; }
}
