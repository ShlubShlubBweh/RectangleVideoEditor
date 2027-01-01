namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the spatial properties of one effect instance's hitbox.
/// </summary>
public class Hitbox
{
    /// <summary>
    /// Position of the hitbox origin in video output coordinates.
    /// </summary>
    public double OriginX { get; set; }

    public double OriginY { get; set; }

    /// <summary>
    /// Position of the hitbox body relative to the hitbox origin.
    /// </summary>
    public int BodyOffsetX { get; set; }

    public int BodyOffsetY { get; set; }

    /// <summary>
    /// Dimensions of the hitbox body.
    /// </summary>
    public int BodyWidth { get; set; }

    public int BodyHeight { get; set; }

    /// <summary>
    /// Whether the hitbox body is horizontally flipped.
    /// </summary>
    public bool HorizontalFlip { get; set; }

    /// <summary>
    /// Whether the hitbox body is vertically flipped.
    /// </summary>
    public bool VerticalFlip { get; set; }

    /// <summary>
    /// Clockwise rotation of the entire hitbox, in degrees.
    /// Supported values are 0, 90, 180 and 270.
    /// </summary>
    public int Rotation { get; set; }

    /// <summary>
    /// Whether effect output is clipped to the hitbox body.
    /// </summary>
    public bool ClipToBody { get; set; }

    /// <summary>
    /// Determines how the hitbox body dimensions are managed.
    /// </summary>
    public EffectHitboxBodySizingMode BodySizingMode { get; set; } =
        EffectHitboxBodySizingMode.Fixed;
}