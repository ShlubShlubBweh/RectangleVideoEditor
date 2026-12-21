
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to edit one field of an effect parameter.
/// </summary>
public class EffectParameterFieldViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; }

    public EffectParameterFieldMetadata Metadata { get; }

    private readonly EffectParameterInstance _instance;

    public double NumericValue
    {
        get
        {
            if (!_instance.InitialValues.TryGetValue(
                Id,
                out object? value))
            {
                return 0;
            }

            return Convert.ToDouble(value);
        }

        set
        {
            if (NumericValue == value)
                return;

            _instance.InitialValues[Id] = value;

            OnPropertyChanged();
        }
    }

    public EffectParameterFieldViewModel(
        string id,
        EffectParameterFieldMetadata metadata,
        EffectParameterInstance instance)
    {
        Id = id;
        Metadata = metadata;
        _instance = instance;
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}
