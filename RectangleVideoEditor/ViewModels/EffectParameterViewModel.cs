using System;
using System.Collections.ObjectModel;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display and edit one effect parameter.
/// </summary>
public class EffectParameterViewModel
{
    public string Id { get; }

    public EffectParameterMetadata Metadata { get; }

    public EffectParameterInstance Instance { get; }

    public ObservableCollection<EffectParameterFieldViewModel> Fields
        { get; } = new();

    public EffectParameterViewModel(
        string id,
        EffectParameterMetadata metadata,
        EffectParameterInstance instance)
    {
        Id = id;
        Metadata = metadata;
        Instance = instance;

        if (Metadata.Type == EffectParameterType.Initial)
        {
            foreach (var field in Metadata.Fields)
            {
                if (!field.Value.HasDefault ||
                    !IsNumeric(field.Value.DefaultValue))
                {
                    continue;
                }

                Fields.Add(
                    new EffectParameterFieldViewModel(
                        field.Key,
                        field.Value,
                        Instance
                    )
                );
            }
        }
    }

    private static bool IsNumeric(object? value)
    {
        return value is byte
            or sbyte
            or short
            or ushort
            or int
            or uint
            or long
            or ulong
            or float
            or double
            or decimal;
    }
}
