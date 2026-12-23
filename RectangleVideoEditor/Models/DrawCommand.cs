
using System.Text.Json.Serialization;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Base class for visual drawing instructions.
/// </summary>

// Telling JSON the property types, so they are preserved
// through load/save.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$commandType")]
[JsonDerivedType(typeof(RectangleData), "rectangle")]
[JsonDerivedType(typeof(SpriteData), "sprite")]
public abstract class DrawCommand
{
}
