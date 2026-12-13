
using System;
using Semver;

namespace RectangleVideoEditor.Validation;

/// <summary>
/// Parses the restricted version-range syntax used by script pack dependencies.
/// </summary>
public static class DependencyVersionRangeParser
{
    private const int MaximumRangeLength = 2048;

    public static bool TryParse(
        string? rangeText,
        out SemVersionRange? parsedRange)
    {
        parsedRange = null;

        if (string.IsNullOrWhiteSpace(rangeText))
            return false;

        if (rangeText.Length > MaximumRangeLength)
            return false;

        string[] comparisons = rangeText.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries
        );

        if (comparisons.Length == 0 || comparisons.Length > 2)
            return false;

        if (!TryReadComparison(
            comparisons[0],
            out string firstOperator))
        {
            return false;
        }

        // If there are two comparisons, they must form
        // a lower bound followed by an upper bound.
        if (comparisons.Length == 2)
        {
            if (firstOperator != ">" &&
                firstOperator != ">=")
            {
                return false;
            }

            if (!TryReadComparison(
                comparisons[1],
                out string secondOperator))
            {
                return false;
            }

            if (secondOperator != "<" &&
                secondOperator != "<=")
            {
                return false;
            }
        }

        if (!SemVersionRange.TryParse(
            rangeText,
            out var libraryRange,
            MaximumRangeLength))
        {
            return false;
        }

        parsedRange = libraryRange;
        return true;
    }

    private static bool TryReadComparison(
        string comparison,
        out string comparisonOperator)
    {
        comparisonOperator = string.Empty;

        string versionText;

        if (comparison.StartsWith(">=", StringComparison.Ordinal))
        {
            comparisonOperator = ">=";
            versionText = comparison[2..];
        }
        else if (comparison.StartsWith("<=", StringComparison.Ordinal))
        {
            comparisonOperator = "<=";
            versionText = comparison[2..];
        }
        else if (comparison.StartsWith(">", StringComparison.Ordinal))
        {
            comparisonOperator = ">";
            versionText = comparison[1..];
        }
        else if (comparison.StartsWith("<", StringComparison.Ordinal))
        {
            comparisonOperator = "<";
            versionText = comparison[1..];
        }
        else if (comparison.StartsWith("=", StringComparison.Ordinal))
        {
            comparisonOperator = "=";
            versionText = comparison[1..];
        }
        else
        {
            // No operator means exact version.
            comparisonOperator = "=";
            versionText = comparison;
        }

        // Build metadata is not allowed in dependency ranges.
        if (versionText.Contains('+'))
            return false;

        return SemanticVersionUtility.TryParse(
            versionText,
            out _
        );
    }
}
