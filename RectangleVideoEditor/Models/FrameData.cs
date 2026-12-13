using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the data of a non-processed frame.
/// This frame must be processed before attempting to be drawn.
/// </summary>
public class FrameData
{
    public List<DrawCommand> Commands { get; set; } = new();
}
