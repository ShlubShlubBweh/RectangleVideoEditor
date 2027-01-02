
using System;
using RectangleVideoEditor.Services;
using Xunit;

namespace RectangleVideoEditor.Tests;

public class PixelRoundingServiceTests
{
    [Theory]
    [InlineData(10.0, 10)]
    [InlineData(10.2, 10)]
    [InlineData(10.5, 11)]
    [InlineData(10.8, 11)]
    [InlineData(-10.0, -10)]
    [InlineData(-10.2, -10)]
    [InlineData(-10.5, -11)]
    [InlineData(-10.8, -11)]
    public void RoundPosition_ReturnsNearestInteger(
        double value,
        int expected)
    {
        Assert.Equal(
            expected,
            PixelRoundingService.RoundPosition(value));
    }

    [Theory]
    [InlineData(10.0, 10)]
    [InlineData(10.2, 10)]
    [InlineData(10.8, 10)]
    [InlineData(-10.2, -11)]
    [InlineData(-10.8, -11)]
    public void RoundOutwardMinimum_RoundsDown(
        double value,
        int expected)
    {
        Assert.Equal(
            expected,
            PixelRoundingService.RoundOutwardMinimum(value));
    }

    [Theory]
    [InlineData(10.0, 10)]
    [InlineData(10.2, 11)]
    [InlineData(10.8, 11)]
    [InlineData(-10.2, -10)]
    [InlineData(-10.8, -10)]
    public void RoundOutwardMaximum_RoundsUp(
        double value,
        int expected)
    {
        Assert.Equal(
            expected,
            PixelRoundingService.RoundOutwardMaximum(value));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RoundingMethods_NonFiniteValue_ThrowArgumentOutOfRangeException(
        double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundPosition(value));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundOutwardMinimum(value));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundOutwardMaximum(value));
    }

    [Theory]
    [InlineData(2147483648.0)]
    [InlineData(-2147483649.0)]
    public void RoundingMethods_OutOfIntegerRange_ThrowArgumentOutOfRangeException(
        double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundPosition(value));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundOutwardMinimum(value));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PixelRoundingService.RoundOutwardMaximum(value));
    }
}
