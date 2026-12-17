
namespace RectangleVideoEditor.Scripting;

public static class SkareDrawingTypes
{
    // ChatGPT : Why a static class with constants instead of
    // an enum? Because Lua communicates drawing types as
    // strings. These constants let C# compare against those
    // strings without duplicating their definitions.
    public const string Rectangle = "rectangle";
    public const string Sprite = "sprite";
}
