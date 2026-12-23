
using System;
using System.Globalization;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents an opaque RGB color using 8-bit sRGB channels.
/// </summary>
public readonly record struct ProjectColor(
    byte Red,
    byte Green,
    byte Blue)
{
    /// <summary>
    /// Converts the color to hexadecimal RGB notation.
    /// </summary>
    public string ToHexString()
    {
        return $"#{Red:X2}{Green:X2}{Blue:X2}";
    }

    /// <summary>
    /// Attempts to create a color from hexadecimal RGB notation.
    /// Accepts both RRGGBB and #RRGGBB.
    /// </summary>
    public static bool TryParseHex(
        string? value,
        out ProjectColor color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        value = value.Trim();

        ReadOnlySpan<char> hex = value.AsSpan();

        if (hex.Length == 7 && hex[0] == '#')
        {
            hex = hex[1..];
        }
        else if (hex.Length != 6)
        {
            return false;
        }

        if (!byte.TryParse(
                hex[..2],
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out byte red) ||
            !byte.TryParse(
                hex[2..4],
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out byte green) ||
            !byte.TryParse(
                hex[4..6],
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out byte blue))
        {
            return false;
        }

        color = new ProjectColor(red, green, blue);
        return true;
    }
}
