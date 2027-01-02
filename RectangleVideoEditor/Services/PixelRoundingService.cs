
using System;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Provides consistent rounding operations for pixel-aligned geometry.
/// </summary>
public static class PixelRoundingService
{
    /// <summary>
    /// Rounds a position to the nearest integer pixel.
    /// Midpoints are rounded away from zero.
    /// </summary>
    public static int RoundPosition(double value)
    {
        ValidateFinite(value);

        return ToInt32(
            Math.Round(value, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Rounds a minimum boundary outward, towards negative infinity.
    /// </summary>
    public static int RoundOutwardMinimum(double value)
    {
        ValidateFinite(value);

        return ToInt32(Math.Floor(value));
    }

    /// <summary>
    /// Rounds a maximum boundary outward, towards positive infinity.
    /// </summary>
    public static int RoundOutwardMaximum(double value)
    {
        ValidateFinite(value);

        return ToInt32(Math.Ceiling(value));
    }

    private static void ValidateFinite(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Pixel coordinates must be finite.");
        }
    }

    private static int ToInt32(double value)
    {
        if (value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Rounded pixel coordinate exceeds the supported integer range.");
        }

        return (int)value;
    }
}
