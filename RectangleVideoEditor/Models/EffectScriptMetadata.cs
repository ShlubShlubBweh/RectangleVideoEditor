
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

    /// <summary>
    /// Describes the initial hitbox configuration and available behaviors
    /// for an effect script.
    /// </summary>
    public class EffectHitboxMetadata
    {
        /// <summary>
        /// Initial position of the hitbox origin.
        /// </summary>
        public double OriginX { get; set; }

        public double OriginY { get; set; }

        /// <summary>
        /// Initial position of the hitbox body relative to its origin.
        /// </summary>
        public int BodyOffsetX { get; set; }

        public int BodyOffsetY { get; set; }

        /// <summary>
        /// Initial dimensions of the hitbox body.
        /// Ignored when BodySizingMode is Automatic.
        /// </summary>
        public int BodyWidth { get; set; }

        public int BodyHeight { get; set; }

        /// <summary>
        /// Determines how the hitbox body dimensions are managed.
        /// </summary>
        public EffectHitboxBodySizingMode BodySizingMode { get; set; } =
            EffectHitboxBodySizingMode.Fixed;

        /// <summary>
        /// Whether the user can rotate this hitbox.
        /// </summary>
        public bool RotationEnabled { get; set; }

        /// <summary>
        /// Whether the effect output can be clipped to the hitbox body.
        /// </summary>
        public bool ClipToBody { get; set; }
    }

    /// <summary>
    /// Determines how the hitbox body dimensions are managed.
    /// </summary>
    public enum EffectHitboxBodySizingMode
    {
        Fixed,
        Resizable,
        Automatic
    }

    /// <summary>
    /// Initial hitbox configuration and available hitbox behaviors.
    /// </summary>
    public EffectHitboxMetadata Hitbox { get; set; } = new();
}
