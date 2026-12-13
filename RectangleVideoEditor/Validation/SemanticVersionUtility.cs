
using System;
using Semver;

namespace RectangleVideoEditor.Validation;

public static class SemanticVersionUtility
{
    /// <summary>
    /// Attempts to parse a strict Semantic Version 2.0.0 string.
    /// </summary>
    public static bool TryParse(
        string? version,
        out SemVersion? parsedVersion)
    {
        parsedVersion = null;

        if (string.IsNullOrWhiteSpace(version))
            return false;

        return SemVersion.TryParse(
            version,
            SemVersionStyles.Strict,
            out parsedVersion
        );
    }

    /// <summary>
    /// Compares two versions according to SemVer precedence.
    /// Build metadata is ignored.
    /// </summary>
    public static int ComparePrecedence(
        SemVersion first,
        SemVersion second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        return first.ComparePrecedenceTo(second);
    }

    /// <summary>
    /// Determines whether two versions have equal precedence.
    /// Build metadata is ignored.
    /// </summary>
    public static bool HaveSamePrecedence(
        SemVersion first,
        SemVersion second)
    {
        return ComparePrecedence(first, second) == 0;
    }
}
