using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the data of a frame.
/// Used for frames that have been processed / optimized.
/// </summary>
public class ProcessedFrame
{
    public List<DrawCommand> Commands { get; set; } = new();
}