
using System;
using System.Collections.Generic;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Evaluates the state of an effect parameter at a particular frame.
/// </summary>
public static class EffectParameterEvaluator
{
    /// <summary>
    /// Evaluates one parameter at a frame relative to the start
    /// of its parent effect.
    /// </summary>
    public static EvaluatedEffectParameter Evaluate(
        EffectParameterMetadata metadata,
        EffectParameterInstance instance,
        int effectFrame,
        int framesPerSecond)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(instance);

        if (effectFrame < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectFrame),
                "The effect frame cannot be negative."
            );
        }

        if (framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(framesPerSecond),
                "Frames per second must be greater than zero."
            );
        }

        EvaluatedEffectParameter result;

        switch (metadata.Type)
        {
            case EffectParameterType.Initial:
                result = new EvaluatedEffectParameter
                {
                    State = new Dictionary<string, object?>(
                        instance.InitialValues
                    )
                };
                break;

            case EffectParameterType.Event:
                result = EvaluateEvent(
                    metadata,
                    instance,
                    effectFrame,
                    framesPerSecond
                );
                break;

            case EffectParameterType.Gradual:
                result = EvaluateGradual(
                    metadata,
                    instance,
                    effectFrame,
                    framesPerSecond
                );
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(metadata),
                    metadata.Type,
                    "Unsupported effect parameter type."
                );
        }

        result.KeyFrames = new List<EffectParameterKeyFrame>(
            instance.KeyFrames
        );

        return result;
    }

    /// <summary>
    /// Evaluates an Event parameter.
    /// </summary>
    private static EvaluatedEffectParameter EvaluateEvent(
        EffectParameterMetadata metadata,
        EffectParameterInstance instance,
        int effectFrame,
        int framesPerSecond)
    {
        var result = new EvaluatedEffectParameter
        {
            State = CreateDefaultState(metadata)
        };

        EffectParameterKeyFrame? mostRecentKeyFrame = null;

        foreach (var keyFrame in instance.KeyFrames)
        {
            if (
                keyFrame.Frame <= effectFrame
                && (
                    mostRecentKeyFrame == null
                    || keyFrame.Frame >= mostRecentKeyFrame.Frame
                )
            )
            {
                mostRecentKeyFrame = keyFrame;
            }
        }

        if (mostRecentKeyFrame == null)
        {
            return result;
        }

        result.State = new Dictionary<string, object?>(
            mostRecentKeyFrame.State
        );

        result.TimeSinceKeyframeSeconds =
            (effectFrame - mostRecentKeyFrame.Frame)
            / (double)framesPerSecond;

        return result;
    }

    /// <summary>
    /// Evaluates a Gradual parameter.
    /// </summary>
    private static EvaluatedEffectParameter EvaluateGradual(
        EffectParameterMetadata metadata,
        EffectParameterInstance instance,
        int effectFrame,
        int framesPerSecond)
    {
        var result = new EvaluatedEffectParameter
        {
            State = CreateDefaultState(metadata)
        };

        EffectParameterKeyFrame? currentKeyFrame = null;
        EffectParameterKeyFrame? nextKeyFrame = null;

        // Find the most recent keyframe and the next keyframe.
        // This works even if the keyframes are not stored in frame order.
        foreach (var keyFrame in instance.KeyFrames)
        {
            if (keyFrame.Frame <= effectFrame)
            {
                if (
                    currentKeyFrame == null
                    || keyFrame.Frame >= currentKeyFrame.Frame
                )
                {
                    currentKeyFrame = keyFrame;
                }
            }
            else
            {
                if (
                    nextKeyFrame == null
                    || keyFrame.Frame < nextKeyFrame.Frame
                )
                {
                    nextKeyFrame = keyFrame;
                }
            }
        }

        // Before the first keyframe, use the default state.
        if (currentKeyFrame == null)
        {
            return result;
        }

        // Begin with the complete state of the current keyframe.
        result.State = new Dictionary<string, object?>(
            currentKeyFrame.State
        );

        result.TimeSinceKeyframeSeconds =
            (effectFrame - currentKeyFrame.Frame)
            / (double)framesPerSecond;

        // There is no following keyframe, so nothing to interpolate.
        if (nextKeyFrame == null)
        {
            return result;
        }

        // Find the field marked as gradual in the metadata.
        string? gradualFieldName = null;

        foreach (var field in metadata.Fields)
        {
            if (field.Value.IsGradual)
            {
                gradualFieldName = field.Key;
                break;
            }
        }

        if (gradualFieldName == null)
        {
            throw new InvalidOperationException(
                "A Gradual parameter must have a gradual field."
            );
        }

        if (
            !currentKeyFrame.State.TryGetValue(
                gradualFieldName,
                out var startValue
            )
        )
        {
            throw new InvalidOperationException(
                $"Keyframe at frame {currentKeyFrame.Frame} "
                + $"does not contain gradual field '{gradualFieldName}'."
            );
        }

        if (
            !nextKeyFrame.State.TryGetValue(
                gradualFieldName,
                out var endValue
            )
        )
        {
            throw new InvalidOperationException(
                $"Keyframe at frame {nextKeyFrame.Frame} "
                + $"does not contain gradual field '{gradualFieldName}'."
            );
        }

        double start = GetNumericValue(startValue, gradualFieldName);
        double end = GetNumericValue(endValue, gradualFieldName);

        double progress =
            (effectFrame - currentKeyFrame.Frame)
            / (double)(nextKeyFrame.Frame - currentKeyFrame.Frame);

        progress = Math.Clamp(progress, 0.0, 1.0);

        double adjustedProgress = ApplyInterpolation(
            progress,
            currentKeyFrame.Interpolation
        );

        double interpolatedValue =
            start + (end - start) * adjustedProgress;

        result.State[gradualFieldName] = interpolatedValue;

        return result;
    }

    /// <summary>
    /// Applies an interpolation mode to a progress value between 0 and 1.
    /// </summary>
    private static double ApplyInterpolation(
        double progress,
        EffectInterpolationMode interpolation)
    {
        switch (interpolation)
        {
            case EffectInterpolationMode.Hold:
                return 0.0;

            case EffectInterpolationMode.Linear:
                return progress;

            case EffectInterpolationMode.EaseIn:
                return progress * progress;

            case EffectInterpolationMode.EaseOut:
                return 1.0 - Math.Pow(1.0 - progress, 2.0);

            case EffectInterpolationMode.EaseInOut:
                if (progress < 0.5)
                {
                    return 2.0 * progress * progress;
                }

                return 1.0
                    - Math.Pow(-2.0 * progress + 2.0, 2.0) / 2.0;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(interpolation),
                    interpolation,
                    "Unsupported interpolation mode."
                );
        }
    }

    /// <summary>
    /// Converts a supported numeric value into a double.
    /// </summary>
    private static double GetNumericValue(
        object? value,
        string fieldName)
    {
        return value switch
        {
            double number => number,
            float number => number,
            decimal number => (double)number,
            long number => number,
            int number => number,
            short number => number,
            byte number => number,

            _ => throw new InvalidOperationException(
                $"The gradual field '{fieldName}' must contain "
                + "a numeric value in every keyframe."
            )
        };
    }

    /// <summary>
    /// Creates the default state for an Event or Gradual parameter.
    /// </summary>
    private static Dictionary<string, object?> CreateDefaultState(
        EffectParameterMetadata metadata)
    {
        var state = new Dictionary<string, object?>();

        foreach (var field in metadata.Fields)
        {
            object? value;

            if (field.Value.HasDefault)
            {
                value = field.Value.DefaultValue;
            }
            else if (
                metadata.Type == EffectParameterType.Gradual
                && field.Value.IsGradual
            )
            {
                value = 0.0;
            }
            else
            {
                value = null;
            }

            state.Add(field.Key, value);
        }

        return state;
    }
}
