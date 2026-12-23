
namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores data for the rectangle palette.
/// </summary>
public class ProjectPalette
{
    public ProjectColor[] PaletteColors { get; set; } = new[]
    {
        new ProjectColor(128, 128, 128),
        new ProjectColor(255, 255, 255),
        new ProjectColor(255, 0, 0),
        new ProjectColor(0, 0, 255)
    };
}
