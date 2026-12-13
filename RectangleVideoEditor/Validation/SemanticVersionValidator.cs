namespace RectangleVideoEditor.Validation;

public static class SemanticVersionValidator
{
    public static bool IsValid(string? version)
    {
        return SemanticVersionUtility.TryParse(
            version,
            out _
        );
    }
}