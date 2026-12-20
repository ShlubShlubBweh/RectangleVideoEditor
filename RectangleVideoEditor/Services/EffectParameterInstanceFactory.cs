
using System;
using System.Collections.Generic;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Creates initialized parameter instances from effect metadata.
/// </summary>
public static class EffectParameterInstanceFactory
{
    /// <summary>
    /// Creates an instance of a parameter using its metadata defaults.
    /// </summary>
    public static EffectParameterInstance Create(
        EffectParameterMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var instance = new EffectParameterInstance();

        switch (metadata.Type)
        {
            case EffectParameterType.Initial:
                InitializeInitialParameter(metadata, instance);
                break;

            case EffectParameterType.Event:
            case EffectParameterType.Gradual:
                // Event and Gradual parameters begin without keyframes.
                // Their default state is supplied during evaluation.
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(metadata),
                    metadata.Type,
                    "Unsupported effect parameter type."
                );
        }

        return instance;
    }

    private static void InitializeInitialParameter(
        EffectParameterMetadata metadata,
        EffectParameterInstance instance)
    {
        foreach (var field in metadata.Fields)
        {
            instance.InitialValues.Add(
                field.Key,
                field.Value.DefaultValue
            );
        }
    }
}
