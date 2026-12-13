using Avalonia.Media;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores data for the rectangle palette.
/// </summary>
public class ProjectPalette
{
    public Color[] PaletteColors { get; set; } = new[]
    {
        Colors.Gray,
        Colors.White,
        Colors.Red,
        Colors.Blue
    };
}
