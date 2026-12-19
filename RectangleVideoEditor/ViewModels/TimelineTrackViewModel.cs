
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one timeline track.
/// </summary>
public class TimelineTrackViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public TimelineTrack Track { get; }

    public ObservableCollection<TimelineAudioClipViewModel> AudioClips { get; }
        = new();

    public ObservableCollection<TimelineEffectViewModel> Effects { get; }
        = new();

    private bool _isSelected;

    /// <summary>
    /// Indicates whether this track is part of the current selection.
    /// </summary>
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

    private bool _isPrimarySelected;

    /// <summary>
    /// Indicates whether this is the primary selected track.
    /// </summary>
    public bool IsPrimarySelected
    {
        get => _isPrimarySelected;
        set
        {
            if (_isPrimarySelected == value)
                return;

            _isPrimarySelected = value;
            OnPropertyChanged();
        }
    }

    public TimelineTrackViewModel(TimelineTrack track)
    {
        Track = track;
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}
