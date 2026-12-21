using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the evaluated state of one effect parameter at a particular frame.
/// </summary>
public class EvaluatedEffectParameter
{
    /// <summary>
    /// The parameter's evaluated field values.
    /// The dictionary key is the field identifier declared in metadata.
    /// </summary>
    public Dictionary<string, object?> State { get; set; } = new();

    /// <summary>
    /// Time elapsed since the most recent keyframe, in seconds.
    /// Null when the parameter has no applicable keyframe.
    /// Initial parameters always have a null value.
    /// </summary>
    public double? TimeSinceKeyframeSeconds { get; set; }

    /// <summary>
    /// The complete authored keyframe sequence for this parameter.
    /// Initial parameters have an empty keyframe list.
    /// </summary>
    public List<EffectParameterKeyFrame> KeyFrames { get; set; } = new();
}