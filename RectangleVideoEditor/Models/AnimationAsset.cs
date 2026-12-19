
namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores an animation atlas image and its complete Aseprite JSON metadata.
/// </summary>
public class AnimationAsset : SpriteAsset
{
    /// <summary>
    /// Complete JSON metadata exported by Aseprite.
    /// Stored as JSON text so the original structure and values can
    /// be reconstructed when the asset is passed to Lua.
    /// </summary>
    public string MetadataJson { get; set; } = string.Empty;
}
