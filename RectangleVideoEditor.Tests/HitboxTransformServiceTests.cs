using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;
using Xunit;

namespace RectangleVideoEditor.Tests;

public class HitboxTransformServiceTests
{
    [Fact]
    public void TransformPoint_NoTransformations_ReturnsTranslatedPoint()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0
        };

        var result = HitboxTransformService.TransformPoint(
            10.0,
            20.0,
            hitbox
        );

        Assert.Equal(110.0, result.X);
        Assert.Equal(70.0, result.Y);
    }

    [Fact]
    public void TransformPoint_HorizontalFlip_ReflectsXCoordinate()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            HorizontalFlip = true
        };

        var result = HitboxTransformService.TransformPoint(
            10.0,
            20.0,
            hitbox
        );

        Assert.Equal(90.0, result.X);
        Assert.Equal(70.0, result.Y);
    }

    [Fact]
    public void TransformPoint_VerticalFlip_ReflectsYCoordinate()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            VerticalFlip = true
        };

        var result = HitboxTransformService.TransformPoint(
            10.0,
            20.0,
            hitbox
        );

        Assert.Equal(110.0, result.X);
        Assert.Equal(30.0, result.Y);
    }

    [Theory]
    [InlineData(0, 110.0, 70.0)]
    [InlineData(90, 80.0, 60.0)]
    [InlineData(180, 90.0, 30.0)]
    [InlineData(270, 120.0, 40.0)]
    public void TransformPoint_Rotation_ProducesCorrectCoordinates(
        int rotation,
        double expectedX,
        double expectedY)
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            Rotation = rotation
        };

        var result = HitboxTransformService.TransformPoint(
            10.0,
            20.0,
            hitbox
        );

        Assert.Equal(expectedX, result.X);
        Assert.Equal(expectedY, result.Y);
    }

    [Fact]
    public void TransformPoint_FlipsBeforeRotation()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            HorizontalFlip = true,
            Rotation = 90
        };

        var result = HitboxTransformService.TransformPoint(
            10.0,
            20.0,
            hitbox
        );

        // Horizontal flip: (-10, 20)
        // Clockwise rotation: (-20, -10)
        // Translation: (80, 40)
        Assert.Equal(80.0, result.X);
        Assert.Equal(40.0, result.Y);
    }

    [Fact]
    public void TransformPoint_InvalidRotation_ThrowsInvalidOperationException()
    {
        Hitbox hitbox = new()
        {
            Rotation = 45
        };

        Assert.Throws<InvalidOperationException>(() =>
            HitboxTransformService.TransformPoint(10.0, 20.0, hitbox)
        );
    }

    [Fact]
    public void TransformPoint_NonFinitePoint_ThrowsArgumentOutOfRangeException()
    {
        Hitbox hitbox = new();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            HitboxTransformService.TransformPoint(
                double.NaN,
                20.0,
                hitbox
            )
        );
    }

    [Fact]
    public void TransformPoint_NonFiniteOrigin_ThrowsInvalidOperationException()
    {
        Hitbox hitbox = new()
        {
            OriginX = double.PositiveInfinity
        };

        Assert.Throws<InvalidOperationException>(() =>
            HitboxTransformService.TransformPoint(10.0, 20.0, hitbox)
        );
    }

    [Fact]
    public void TransformPoint_NullHitbox_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            HitboxTransformService.TransformPoint(10.0, 20.0, null!)
        );
    }

    [Theory]
    [InlineData(0, 10, 20, 4, 2)]
    [InlineData(90, 8, 20, 2, 4)]
    [InlineData(180, 6, 18, 4, 2)]
    [InlineData(270, 10, 16, 2, 4)]
    public void TransformRectangle_RotatedHitbox_ReturnsCorrectBounds(
        int rotation,
        double expectedX,
        double expectedY,
        int expectedWidth,
        int expectedHeight)
    {
        var hitbox = new Hitbox
        {
            OriginX = 10,
            OriginY = 20,
            Rotation = rotation
        };

        var rectangle = new RectangleData
        {
            X = 0,
            Y = 0,
            Width = 4,
            Height = 2,
            ColorIndex = 1
        };

        RectangleData result =
            HitboxTransformService.TransformRectangle(
                rectangle,
                hitbox
            );

        Assert.Equal(expectedX, result.X);
        Assert.Equal(expectedY, result.Y);
        Assert.Equal(expectedWidth, result.Width);
        Assert.Equal(expectedHeight, result.Height);
        Assert.Equal(1, result.ColorIndex);
    }

    [Fact]
    public void GetTransformedBodyBounds_NoTransformations_ReturnsTranslatedBounds()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            BodyOffsetX = 10,
            BodyOffsetY = 20,
            BodyWidth = 30,
            BodyHeight = 40
        };

        var result =
            HitboxTransformService.GetTransformedBodyBounds(hitbox);

        Assert.Equal(110.0, result.Left);
        Assert.Equal(70.0, result.Top);
        Assert.Equal(140.0, result.Right);
        Assert.Equal(110.0, result.Bottom);
    }

    [Theory]
    [InlineData(true, false, 60.0, 70.0, 90.0, 110.0)]
    [InlineData(false, true, 110.0, -10.0, 140.0, 30.0)]
    [InlineData(true, true, 60.0, -10.0, 90.0, 30.0)]
    public void GetTransformedBodyBounds_Flips_ReturnsCorrectBounds(
    bool horizontalFlip,
    bool verticalFlip,
    double expectedLeft,
    double expectedTop,
    double expectedRight,
    double expectedBottom)
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            BodyOffsetX = 10,
            BodyOffsetY = 20,
            BodyWidth = 30,
            BodyHeight = 40,
            HorizontalFlip = horizontalFlip,
            VerticalFlip = verticalFlip
        };

        var result =
            HitboxTransformService.GetTransformedBodyBounds(hitbox);

        Assert.Equal(expectedLeft, result.Left);
        Assert.Equal(expectedTop, result.Top);
        Assert.Equal(expectedRight, result.Right);
        Assert.Equal(expectedBottom, result.Bottom);
    }

    [Theory]
    [InlineData(0, 110.0, 70.0, 140.0, 110.0)]
    [InlineData(90, 40.0, 60.0, 80.0, 90.0)]
    [InlineData(180, 60.0, -10.0, 90.0, 30.0)]
    [InlineData(270, 120.0, 10.0, 160.0, 40.0)]
    public void GetTransformedBodyBounds_Rotation_ReturnsCorrectBounds(
    int rotation,
    double expectedLeft,
    double expectedTop,
    double expectedRight,
    double expectedBottom)
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            BodyOffsetX = 10,
            BodyOffsetY = 20,
            BodyWidth = 30,
            BodyHeight = 40,
            Rotation = rotation
        };

        var result =
            HitboxTransformService.GetTransformedBodyBounds(hitbox);

        Assert.Equal(expectedLeft, result.Left);
        Assert.Equal(expectedTop, result.Top);
        Assert.Equal(expectedRight, result.Right);
        Assert.Equal(expectedBottom, result.Bottom);
    }

    [Fact]
    public void GetTransformedBodyBounds_FractionalOrigin_PreservesPrecision()
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.5,
            OriginY = 50.25,
            BodyOffsetX = 1,
            BodyOffsetY = -2,
            BodyWidth = 4,
            BodyHeight = 6
        };

        var result =
            HitboxTransformService.GetTransformedBodyBounds(hitbox);

        Assert.Equal(101.5, result.Left);
        Assert.Equal(48.25, result.Top);
        Assert.Equal(105.5, result.Right);
        Assert.Equal(54.25, result.Bottom);
    }

    [Theory]
    [InlineData(0, 10, 100.0, 50.0, 100.0, 60.0)]
    [InlineData(10, 0, 100.0, 50.0, 110.0, 50.0)]
    [InlineData(0, 0, 100.0, 50.0, 100.0, 50.0)]
    public void GetTransformedBodyBounds_ZeroDimension_ReturnsCorrectBounds(
    int width,
    int height,
    double expectedLeft,
    double expectedTop,
    double expectedRight,
    double expectedBottom)
    {
        Hitbox hitbox = new()
        {
            OriginX = 100.0,
            OriginY = 50.0,
            BodyWidth = width,
            BodyHeight = height
        };

        var result =
            HitboxTransformService.GetTransformedBodyBounds(hitbox);

        Assert.Equal(expectedLeft, result.Left);
        Assert.Equal(expectedTop, result.Top);
        Assert.Equal(expectedRight, result.Right);
        Assert.Equal(expectedBottom, result.Bottom);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    [InlineData(-1, -1)]
    public void GetTransformedBodyBounds_NegativeDimensions_ThrowsInvalidOperationException(
    int width,
    int height)
    {
        Hitbox hitbox = new()
        {
            BodyWidth = width,
            BodyHeight = height
        };

        Assert.Throws<InvalidOperationException>(() =>
            HitboxTransformService.GetTransformedBodyBounds(hitbox)
        );
    }
}