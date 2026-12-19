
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

    public double Left { get; }

    public double Width { get; }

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

        double startTime =
            effect.StartFrame / (double)framesPerSecond;

        double duration =
            effect.DurationFrames / (double)framesPerSecond;

        Left = startTime * 100.0;
        Width = duration * 100.0;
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
