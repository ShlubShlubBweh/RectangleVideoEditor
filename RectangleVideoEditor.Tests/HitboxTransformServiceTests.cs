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

    [Theory]
    [InlineData(0, 13, 24, 8, 4)]
    [InlineData(90, 4, 23, 4, 8)]
    [InlineData(180, 1, 14, 8, 4)]
    [InlineData(270, 14, 11, 4, 8)]
    public void GetPixelAlignedBodyBounds_Rotation_ReturnsExpectedBounds(
    int rotation,
    int expectedLeft,
    int expectedTop,
    int expectedWidth,
    int expectedHeight)
    {
        var hitbox = new Hitbox
        {
            OriginX = 10.5,
            OriginY = 20.5,

            BodyOffsetX = 2,
            BodyOffsetY = 3,
            BodyWidth = 8,
            BodyHeight = 4,

            Rotation = rotation
        };

        var bounds =
            HitboxTransformService.GetPixelAlignedBodyBounds(hitbox);

        Assert.Equal(expectedLeft, bounds.Left);
        Assert.Equal(expectedTop, bounds.Top);
        Assert.Equal(expectedLeft + expectedWidth, bounds.Right);
        Assert.Equal(expectedTop + expectedHeight, bounds.Bottom);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void GetPixelAlignedBodyBounds_Flips_PreservesDimensions(
    bool horizontalFlip,
    bool verticalFlip)
    {
        var hitbox = new Hitbox
        {
            OriginX = 10.5,
            OriginY = 20.5,

            BodyOffsetX = 2,
            BodyOffsetY = 3,
            BodyWidth = 8,
            BodyHeight = 4,

            HorizontalFlip = horizontalFlip,
            VerticalFlip = verticalFlip,
            Rotation = 0
        };

        var bounds =
            HitboxTransformService.GetPixelAlignedBodyBounds(hitbox);

        Assert.Equal(8, bounds.Right - bounds.Left);
        Assert.Equal(4, bounds.Bottom - bounds.Top);
    }

    [Fact]
    public void TransformAndClipRectangle_ClippingDisabled_ReturnsTransformedRectangle()
    {
        var rectangle = new RectangleData
        {
            X = 5,
            Y = 6,
            Width = 10,
            Height = 8,
            ColorIndex = 2
        };

        var hitbox = new Hitbox
        {
            OriginX = 20.5,
            OriginY = 30.5,
            ClipToBody = false
        };

        var result =
            HitboxTransformService.TransformAndClipRectangle(rectangle, hitbox);

        Assert.NotNull(result);

        Assert.Equal(26, result.X);
        Assert.Equal(37, result.Y);
        Assert.Equal(10, result.Width);
        Assert.Equal(8, result.Height);
        Assert.Equal(2, result.ColorIndex);
    }

    [Fact]
    public void TransformAndClipRectangle_PartiallyOutsideBody_ClipsRectangle()
    {
        var rectangle = new RectangleData
        {
            X = 5,
            Y = 5,
            Width = 10,
            Height = 10,
            ColorIndex = 1
        };

        var hitbox = new Hitbox
        {
            BodyOffsetX = 0,
            BodyOffsetY = 0,
            BodyWidth = 10,
            BodyHeight = 10,
            ClipToBody = true
        };

        var result =
            HitboxTransformService.TransformAndClipRectangle(rectangle, hitbox);

        Assert.NotNull(result);

        Assert.Equal(5, result.X);
        Assert.Equal(5, result.Y);
        Assert.Equal(5, result.Width);
        Assert.Equal(5, result.Height);
        Assert.Equal(1, result.ColorIndex);
    }

    [Fact]
    public void TransformAndClipRectangle_CompletelyOutsideBody_ReturnsNull()
    {
        var rectangle = new RectangleData
        {
            X = 20,
            Y = 20,
            Width = 5,
            Height = 5,
            ColorIndex = 0
        };

        var hitbox = new Hitbox
        {
            BodyWidth = 10,
            BodyHeight = 10,
            ClipToBody = true
        };

        var result =
            HitboxTransformService.TransformAndClipRectangle(rectangle, hitbox);

        Assert.Null(result);
    }

    [Fact]
    public void TransformAndClipRectangle_RotatedHitbox_ClipsAgainstTransformedBody()
    {
        var rectangle = new RectangleData
        {
            X = -2,
            Y = -2,
            Width = 6,
            Height = 6,
            ColorIndex = 3
        };

        var hitbox = new Hitbox
        {
            OriginX = 20,
            OriginY = 20,

            BodyOffsetX = 0,
            BodyOffsetY = 0,
            BodyWidth = 10,
            BodyHeight = 4,

            Rotation = 90,
            ClipToBody = true
        };

        var result =
            HitboxTransformService.TransformAndClipRectangle(rectangle, hitbox);

        Assert.NotNull(result);

        Assert.Equal(16, result.X);
        Assert.Equal(20, result.Y);
        Assert.Equal(4, result.Width);
        Assert.Equal(4, result.Height);
    }

    [Theory]
    [InlineData(false, false, 0, 110, 220)]
    [InlineData(true, false, 0, 80, 220)]
    [InlineData(false, true, 0, 110, 168)]
    [InlineData(true, true, 0, 80, 168)]

    [InlineData(false, false, 90, 69, 209)]
    [InlineData(true, false, 90, 69, 179)]
    [InlineData(false, true, 90, 121, 209)]
    [InlineData(true, true, 90, 121, 179)]

    [InlineData(false, false, 180, 80, 168)]
    [InlineData(true, false, 180, 110, 168)]
    [InlineData(false, true, 180, 80, 220)]
    [InlineData(true, true, 180, 110, 220)]

    [InlineData(false, false, 270, 121, 179)]
    [InlineData(true, false, 270, 121, 209)]
    [InlineData(false, true, 270, 69, 179)]
    [InlineData(true, true, 270, 69, 209)]
    public void TransformSprite_FlipsAndRotation_TransformsPivotCorrectly(
    bool horizontalFlip,
    bool verticalFlip,
    int rotation,
    double expectedX,
    double expectedY)
    {
        var sprite = new SpriteData
        {
            AssetId = Guid.NewGuid(),

            X = 10,
            Y = 20,

            SourceX = 3,
            SourceY = 4,

            Width = 16,
            Height = 12,

            Rotation = 90,
            OriginX = 5,
            OriginY = 6,

            AlphaThreshold = 100
        };

        var hitbox = new Hitbox
        {
            OriginX = 100,
            OriginY = 200,

            HorizontalFlip = horizontalFlip,
            VerticalFlip = verticalFlip,
            Rotation = rotation
        };

        SpriteData result =
            HitboxTransformService.TransformSprite(sprite, hitbox);

        Assert.Equal(expectedX, result.X);
        Assert.Equal(expectedY, result.Y);

        // Original sprite properties must remain unchanged.
        Assert.Equal(sprite.AssetId, result.AssetId);

        Assert.Equal(sprite.SourceX, result.SourceX);
        Assert.Equal(sprite.SourceY, result.SourceY);

        Assert.Equal(sprite.Width, result.Width);
        Assert.Equal(sprite.Height, result.Height);

        Assert.Equal(sprite.Rotation, result.Rotation);
        Assert.Equal(sprite.OriginX, result.OriginX);
        Assert.Equal(sprite.OriginY, result.OriginY);

        Assert.Equal(sprite.AlphaThreshold, result.AlphaThreshold);

        // Hitbox transformations must be forwarded to the renderer.
        Assert.Equal(horizontalFlip, result.HitboxHorizontalFlip);
        Assert.Equal(verticalFlip, result.HitboxVerticalFlip);
        Assert.Equal(rotation, result.HitboxRotation);
    }

    [Fact]
    public void GetSpriteOutputClip_ClipsAgainstHitboxBody()
    {
        var sprite = new SpriteData
        {
            X = 5,
            Y = 5,
            Width = 10,
            Height = 8,
            OriginX = 0,
            OriginY = 0
        };

        var hitbox = new Hitbox
        {
            OriginX = 0,
            OriginY = 0,
            BodyOffsetX = 8,
            BodyOffsetY = 7,
            BodyWidth = 5,
            BodyHeight = 4,
            ClipToBody = true
        };

        var result = HitboxTransformService.GetSpriteOutputClip(
            sprite,
            hitbox);

        Assert.NotNull(result);
        Assert.Equal((3, 2, 2, 2), result.Value);
    }

    [Fact]
    public void GetSpriteOutputClip_ReturnsNullWhenSpriteIsOutsideBody()
    {
        var sprite = new SpriteData
        {
            X = 0,
            Y = 0,
            Width = 4,
            Height = 4
        };

        var hitbox = new Hitbox
        {
            OriginX = 0,
            OriginY = 0,
            BodyOffsetX = 10,
            BodyOffsetY = 10,
            BodyWidth = 5,
            BodyHeight = 5,
            ClipToBody = true
        };

        var result = HitboxTransformService.GetSpriteOutputClip(
            sprite,
            hitbox);

        Assert.Null(result);
    }

    [Fact]
    public void GetSpriteOutputClip_DoesNotClipWhenDisabled()
    {
        var sprite = new SpriteData
        {
            X = 5,
            Y = 5,
            Width = 10,
            Height = 8
        };

        var hitbox = new Hitbox
        {
            OriginX = 0,
            OriginY = 0,
            BodyOffsetX = 8,
            BodyOffsetY = 7,
            BodyWidth = 5,
            BodyHeight = 4,
            ClipToBody = false
        };

        var result = HitboxTransformService.GetSpriteOutputClip(
            sprite,
            hitbox);

        Assert.Equal((0, 0, 0, 0), result);
    }
}