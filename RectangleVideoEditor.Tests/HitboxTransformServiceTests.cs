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
}