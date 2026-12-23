
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the editable UI state for one rectangle palette color.
/// </summary>
public class PaletteColorViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public int ColorIndex { get; }

    public string DisplayName => $"Color {ColorIndex + 1}";

    public IBrush PreviewBrush { get; private set; } =
        new SolidColorBrush(Colors.Black);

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

    public void UpdatePreviewBrush(ProjectColor color)
    {
        PreviewBrush = new SolidColorBrush(
            Color.FromRgb(color.Red, color.Green, color.Blue)
        );

        OnPropertyChanged(nameof(PreviewBrush));
    }

    public PaletteColorViewModel(int colorIndex, string hexValue)
    {
        ColorIndex = colorIndex;
        HexValue = hexValue;

        if (ProjectColor.TryParseHex(hexValue, out ProjectColor color))
        {
            PreviewBrush = new SolidColorBrush(
                Color.FromRgb(color.Red, color.Green, color.Blue)
            );
        }
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}
