
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the parameter data belonging to one particular effect instance.
/// This is separate from the parameter definition in effect metadata.
/// </summary>
public class EffectParameterInstance
{
    /// <summary>
    /// Values for an Initial parameter.
    /// The dictionary key is the field identifier declared in metadata.
    ///
    /// Event and Gradual parameters use their keyframes instead.
    /// </summary>
    public Dictionary<string, object?> InitialValues { get; set; } = new();

    /// <summary>
    /// Keyframes belonging to an Event or Gradual parameter.
    /// Frame numbers are relative to the start of the parent effect.
    /// </summary>
    public List<EffectParameterKeyFrame> KeyFrames { get; set; } = new();
}

/// <summary>
/// Stores one keyframe belonging to an Event or Gradual parameter.
/// </summary>
public class EffectParameterKeyFrame
{
    /// <summary>
    /// Frame number relative to the start of the parent effect.
    /// </summary>
    public int Frame { get; set; }

    /// <summary>
    /// Complete parameter state at this keyframe.
    /// The dictionary key is a field identifier declared in metadata.
    /// </summary>
    public Dictionary<string, object?> State { get; set; } = new();

    /// <summary>
    /// Determines how the gradual field transitions from this keyframe
    /// to the next keyframe.
    ///
    /// Event parameters always use Hold.
    /// </summary>
    public EffectInterpolationMode Interpolation { get; set; } =
        EffectInterpolationMode.Hold;
}

/// <summary>
/// Interpolation modes supported by Gradual parameters.
/// </summary>
public enum EffectInterpolationMode
{
    Hold,
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut
}
