using System;

namespace RectangleVideoEditor.Models;

public class SpriteAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "New Sprite Asset";

    // Original image dimensions, in pixels.
    public int PixelWidth { get; set; }
    public int PixelHeight { get; set; }

    // Image encoded as PNG bytes.
    public byte[] PngData { get; set; } = Array.Empty<byte>();
}
