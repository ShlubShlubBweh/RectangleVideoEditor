
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the editable UI state for one rectangle palette color.
/// </summary>
public class PaletteColorViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public int ColorIndex { get; }

    public string DisplayName => $"Color {ColorIndex + 1}";

    private string _hexValue = "#000000";

    public string HexValue
    {
        get => _hexValue;
        set
        {
            if (_hexValue == value)
                return;

            _hexValue = value;
            OnPropertyChanged();
        }
    }

    public PaletteColorViewModel(int colorIndex, string hexValue)
    {
        ColorIndex = colorIndex;
        HexValue = hexValue;
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}
