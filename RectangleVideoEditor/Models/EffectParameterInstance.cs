
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the values and keyframes of one parameter
/// belonging to a particular timeline effect instance.
/// </summary>
public class EffectParameterInstance
{
    /// <summary>
    /// The values of an Initial parameter.
    /// Unused for Event and Gradual parameters.
    /// </summary>
    public Dictionary<string, object?> InitialState { get; set; } = new();

    /// <summary>
    /// The keyframes of an Event or Gradual parameter.
    /// Unused for Initial parameters.
    /// </summary>
    public List<EffectParameterKeyframe> Keyframes { get; set; } = new();
}

/// <summary>
/// Stores the state of a parameter at a particular effect-local frame.
/// </summary>
public class EffectParameterKeyframe
{
    /// <summary>
    /// Frame position relative to the beginning of the effect.
    /// </summary>
    public int Frame { get; set; }

    /// <summary>
    /// The complete parameter state at this keyframe.
    /// </summary>
    public Dictionary<string, object?> State { get; set; } = new();

    /// <summary>
    /// Interpolation used between this keyframe and the next one.
    /// Event parameters always use Hold.
    /// </summary>
    public EffectParameterInterpolation Interpolation { get; set; }
}

/// <summary>
/// Interpolation modes supported by Gradual parameters.
/// </summary>
public enum EffectParameterInterpolation
{
    Hold,
    Linear,
    EaseIn,
    EaseOut,
    EaseInAndOut
}
