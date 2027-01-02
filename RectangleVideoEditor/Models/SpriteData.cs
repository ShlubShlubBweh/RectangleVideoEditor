using System;

namespace RectangleVideoEditor.Models;

public class SpriteData : DrawCommand
{
    // Identifies the source image.
    public Guid AssetId { get; set; }

    // Position on the video canvas
    public double X { get; set; }
    public double Y { get; set; }

    // Top-Left corner of the selected source region.
    public int SourceX { get; set; }
    public int SourceY { get; set; }

    // Dimensions of the selected source region.
    public int Width { get; set; }
    public int Height { get; set; }

    // Clockwise rotation, in degrees (0, 90, 180 or 270).
    public int Rotation { get; set; }

    // Rotation origin offset, relative to the unrotated sprite's top-left.
    public double OriginX { get; set; }
    public double OriginY { get; set; }

    // Alpha values below this threshold become transparent.
    public byte AlphaThreshold { get; set; } = 128;

    // Additional transformation applied by hitbox.
    // Applied after the transforms ordered by the draw command.
    public bool HitboxHorizontalFlip { get; set; }
    public bool HitboxVerticalFlip { get; set; }
    public int HitboxRotation { get; set; }

    // Number of pixels removed from each edge of the transformed output bitmap.
    // These values are applied after the sprite's own rotation and hitbox transforms.
    public int OutputClipLeft { get; set; }
    public int OutputClipTop { get; set; }
    public int OutputClipRight { get; set; }
    public int OutputClipBottom { get; set; }
}