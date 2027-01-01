namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores data of a rectangle to be drawn on the canvas.
/// </summary>
public class RectangleData : DrawCommand
{
    public double X { get; set; }
    public double Y { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }

    public int ColorIndex { get; set; }
}