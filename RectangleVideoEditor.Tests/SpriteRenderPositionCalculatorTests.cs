
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Rendering;

namespace RectangleVideoEditor.Tests;

public class SpriteRenderPositionCalculatorTests
{
    [Theory]
    [InlineData(false, false, 0, 13, 24)]
    [InlineData(true, false, 0, 17, 24)]
    [InlineData(false, true, 0, 13, 26)]
    [InlineData(true, true, 0, 17, 26)]

    [InlineData(false, false, 90, 16, 23)]
    [InlineData(true, false, 90, 16, 27)]
    [InlineData(false, true, 90, 14, 23)]
    [InlineData(true, true, 90, 14, 27)]

    [InlineData(false, false, 180, 17, 26)]
    [InlineData(true, false, 180, 13, 26)]
    [InlineData(false, true, 180, 17, 24)]
    [InlineData(true, true, 180, 13, 24)]

    [InlineData(false, false, 270, 14, 27)]
    [InlineData(true, false, 270, 14, 23)]
    [InlineData(false, true, 270, 16, 27)]
    [InlineData(true, true, 270, 16, 23)]
    public void CalculateImagePosition_CompensatesForClippingAfterHitboxTransforms(
        bool horizontalFlip,
        bool verticalFlip,
        int hitboxRotation,
        double expectedX,
        double expectedY)
    {
        var sprite = new SpriteData
        {
            X = 10,
            Y = 20,

            Width = 8,
            Height = 5,

            OriginX = 2,
            OriginY = 1,

            Rotation = 0,

            HitboxHorizontalFlip = horizontalFlip,
            HitboxVerticalFlip = verticalFlip,
            HitboxRotation = hitboxRotation,

            OutputClipLeft = 3,
            OutputClipTop = 4
        };

        (double actualX, double actualY) =
            SpriteRenderPositionCalculator.CalculateImagePosition(sprite);

        Assert.Equal(expectedX, actualX);
        Assert.Equal(expectedY, actualY);
    }

    [Theory]
    [InlineData(0, 13, 24)]
    [InlineData(90, 11, 23)]
    [InlineData(180, 9, 21)]
    [InlineData(270, 14, 19)]
    public void CalculateImagePosition_AccountsForSpriteOwnRotation(
        int spriteRotation,
        double expectedX,
        double expectedY)
    {
        var sprite = new SpriteData
        {
            X = 10,
            Y = 20,

            Width = 8,
            Height = 5,

            OriginX = 2,
            OriginY = 1,

            Rotation = spriteRotation,

            OutputClipLeft = 3,
            OutputClipTop = 4
        };

        (double actualX, double actualY) =
            SpriteRenderPositionCalculator.CalculateImagePosition(sprite);

        Assert.Equal(expectedX, actualX);
        Assert.Equal(expectedY, actualY);
    }
}
