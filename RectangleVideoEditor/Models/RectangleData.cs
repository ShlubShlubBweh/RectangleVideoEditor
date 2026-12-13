namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores data of a rectangle to be drawn on the canvas.
/// </summary>
public class RectangleData : DrawCommand
{
    public int X {  get; set; }
    public int Y { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }

    public int ColorIndex { get; set; }
}