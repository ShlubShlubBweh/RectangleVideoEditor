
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
    /// </summary>
    public Dictionary<string, EffectAssetSlotMetadata> AssetSlots
    { get; set; } = new();

    /// <summary>
    /// Parameters declared by this effect script.
    /// </summary>
    public Dictionary<string, EffectParameterMetadata> Parameters
    { get; set; } = new();

    /// <summary>
    /// Initial hitbox configuration and available hitbox behaviors.
    /// </summary>
    public EffectHitboxMetadata Hitbox { get; set; } = new();
}

/// <summary>
/// Describes an individual asset slot declared by an effect.
/// </summary>
public class EffectAssetSlotMetadata
{
    public string DisplayName { get; set; } = string.Empty;

    public string AssetType { get; set; } = string.Empty;

    public bool Required { get; set; }
}

/// <summary>
/// Describes a parameter declared by an effect script.
/// </summary>
public class EffectParameterMetadata
{
    public string DisplayName { get; set; } = string.Empty;

    public string Description { get; set; } = "No description.";

    public EffectParameterType Type { get; set; }

    public Dictionary<string, EffectParameterFieldMetadata> Fields
    { get; set; } = new();
}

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
    public bool HasDefault { get; set; }

    public object? DefaultValue { get; set; }

    public bool IsGradual { get; set; }
}

/// <summary>
/// Describes the initial hitbox configuration and its available behaviors.
/// </summary>
public class EffectHitboxMetadata
{
    /// <summary>
    /// Initial position of the hitbox origin.
    /// </summary>
    public double OriginX { get; set; } = 0.0;

    public double OriginY { get; set; } = 0.0;

    /// <summary>
    /// Initial position of the hitbox body relative to its origin.
    /// </summary>
    public int BodyOffsetX { get; set; } = 0;

    public int BodyOffsetY { get; set; } = 0;

    /// <summary>
    /// Initial dimensions of the hitbox body.
    /// Ignored when BodySizingMode is Automatic.
    /// </summary>
    public int BodyWidth { get; set; } = 0;

    public int BodyHeight { get; set; } = 0;

    /// <summary>
    /// Determines how the hitbox body dimensions are managed.
    /// </summary>
    public EffectHitboxBodySizingMode BodySizingMode { get; set; } =
        EffectHitboxBodySizingMode.Fixed;

    /// <summary>
    /// Whether the user can rotate this hitbox.
    /// </summary>
    public bool RotationEnabled { get; set; } = false;

    public int Rotation { get; set; } = 0;

    // <summary>
    /// Whether the user can control clipping.
    /// </summary>
    public bool ClippingEnabled { get; set; } = false;

    /// <summary>
    /// Whether the effect output can be clipped to the hitbox body.
    /// </summary>
    public bool ClipToBody { get; set; } = false;

    public bool HorizontalFlipEnabled { get; set; } = false;
    public bool HorizontalFlip { get; set; } = false;

    public bool VerticalFlipEnabled { get; set; } = false;
    public bool VerticalFlip { get; set; } = false;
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
