
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one effect on the timeline.
/// </summary>
public class TimelineEffectViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public TimelineEffect Effect { get; }

    public string DisplayName { get; }

    public string DisplayText => DisplayName;

    public string PackVersion => Effect.PackVersion;

    public string EffectScriptPath => Effect.EffectScriptPath;

    public double Left =>
        Effect.StartFrame / (double)_framesPerSecond * 100.0;

    public double Width =>
        Effect.DurationFrames / (double)_framesPerSecond * 100.0;

    private readonly int _framesPerSecond;

    public int DurationFrames
    {
        get => Effect.DurationFrames;

        set
        {
            if (value < 1 || Effect.DurationFrames == value)
                return;

            Effect.DurationFrames = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Width));
        }
    }

    public int StartFrame
    {
        get => Effect.StartFrame;

        set
        {
            if (value < 0 || Effect.StartFrame == value)
                return;

            Effect.StartFrame = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Left));
        }
    }

    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public TimelineEffectViewModel(
        TimelineEffect effect,
        string displayName,
        int framesPerSecond)
    {
        Effect = effect;
        DisplayName = displayName;
        _framesPerSecond = framesPerSecond;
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
