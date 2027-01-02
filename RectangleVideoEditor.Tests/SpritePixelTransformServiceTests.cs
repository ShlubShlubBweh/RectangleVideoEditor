using RectangleVideoEditor.Rendering;

namespace RectangleVideoEditor.Tests;

public class SpritePixelTransformServiceTests
{
    [Theory]
    [InlineData(false, false, 0, 3, 2, "1,2,3,4,5,6")]
    [InlineData(true, false, 0, 3, 2, "3,2,1,6,5,4")]
    [InlineData(false, true, 0, 3, 2, "4,5,6,1,2,3")]
    [InlineData(true, true, 0, 3, 2, "6,5,4,3,2,1")]

    [InlineData(false, false, 90, 2, 3, "4,1,5,2,6,3")]
    [InlineData(true, false, 90, 2, 3, "6,3,5,2,4,1")]
    [InlineData(false, true, 90, 2, 3, "1,4,2,5,3,6")]
    [InlineData(true, true, 90, 2, 3, "3,6,2,5,1,4")]

    [InlineData(false, false, 180, 3, 2, "6,5,4,3,2,1")]
    [InlineData(true, false, 180, 3, 2, "4,5,6,1,2,3")]
    [InlineData(false, true, 180, 3, 2, "3,2,1,6,5,4")]
    [InlineData(true, true, 180, 3, 2, "1,2,3,4,5,6")]

    [InlineData(false, false, 270, 2, 3, "3,6,2,5,1,4")]
    [InlineData(true, false, 270, 2, 3, "1,4,2,5,3,6")]
    [InlineData(false, true, 270, 2, 3, "6,3,5,2,4,1")]
    [InlineData(true, true, 270, 2, 3, "4,1,5,2,6,3")]
    public void Transform_AppliesFlipsAndRotationCorrectly(
        bool horizontalFlip,
        bool verticalFlip,
        int rotation,
        int expectedWidth,
        int expectedHeight,
        string expectedPixels)
    {
        // Each pixel has a unique value in its first BGRA channel.
        byte[] sourcePixels =
        [
            1, 0, 0, 255,
            2, 0, 0, 255,
            3, 0, 0, 255,

            4, 0, 0, 255,
            5, 0, 0, 255,
            6, 0, 0, 255
        ];

        byte[] result = SpritePixelTransformService.Transform(
            sourcePixels,
            3,
            2,
            horizontalFlip,
            verticalFlip,
            rotation,
            out int actualWidth,
            out int actualHeight
        );

        Assert.Equal(expectedWidth, actualWidth);
        Assert.Equal(expectedHeight, actualHeight);

        int[] actualPixels = Enumerable
            .Range(0, result.Length / 4)
            .Select(i => (int)result[i * 4])
            .ToArray();

        int[] expected = expectedPixels
            .Split(',')
            .Select(int.Parse)
            .ToArray();

        Assert.Equal(expected, actualPixels);
    }

    [Fact]
    public void Crop_RemovesPixelsFromAllFourEdges()
    {
        byte[] sourcePixels =
        [
            1, 0, 0, 255,
        2, 0, 0, 255,
        3, 0, 0, 255,
        4, 0, 0, 255,

        5, 0, 0, 255,
        6, 0, 0, 255,
        7, 0, 0, 255,
        8, 0, 0, 255,

        9, 0, 0, 255,
        10, 0, 0, 255,
        11, 0, 0, 255,
        12, 0, 0, 255
        ];

        byte[] result = SpritePixelTransformService.Crop(
            sourcePixels,
            4,
            3,
            1,
            1,
            1,
            0,
            out int outputWidth,
            out int outputHeight);

        Assert.Equal(2, outputWidth);
        Assert.Equal(2, outputHeight);

        int[] actualPixels = Enumerable
            .Range(0, result.Length / 4)
            .Select(i => (int)result[i * 4])
            .ToArray();

        Assert.Equal(new[] { 6, 7, 10, 11 }, actualPixels);
    }

    [Fact]
    public void Crop_WithoutClippingPreservesOriginalPixels()
    {
        byte[] sourcePixels =
        [
            1, 0, 0, 255,
        2, 0, 0, 255
        ];

        byte[] result = SpritePixelTransformService.Crop(
            sourcePixels,
            2,
            1,
            0,
            0,
            0,
            0,
            out int outputWidth,
            out int outputHeight);

        Assert.Equal(2, outputWidth);
        Assert.Equal(1, outputHeight);
        Assert.Equal(sourcePixels, result);
    }

    [Fact]
    public void Crop_RejectsClippingThatRemovesEntireSprite()
    {
        byte[] sourcePixels =
        [
            1, 0, 0, 255,
        2, 0, 0, 255
        ];

        Assert.Throws<InvalidOperationException>(() =>
            SpritePixelTransformService.Crop(
                sourcePixels,
                2,
                1,
                1,
                0,
                1,
                0,
                out _,
                out _));
    }

    [Theory]
    [InlineData(false, false, 0, "5,6")]
    [InlineData(true, false, 0, "5,4")]
    [InlineData(false, true, 0, "2,3")]
    [InlineData(true, true, 0, "2,1")]

    [InlineData(false, false, 90, "2,3")]
    [InlineData(true, false, 90, "2,1")]
    [InlineData(false, true, 90, "5,6")]
    [InlineData(true, true, 90, "5,4")]

    [InlineData(false, false, 180, "2,1")]
    [InlineData(true, false, 180, "2,3")]
    [InlineData(false, true, 180, "5,4")]
    [InlineData(true, true, 180, "5,6")]

    [InlineData(false, false, 270, "5,4")]
    [InlineData(true, false, 270, "5,6")]
    [InlineData(false, true, 270, "2,1")]
    [InlineData(true, true, 270, "2,3")]
    public void TransformThenCrop_AppliesClippingInTransformedPixelSpace(
    bool horizontalFlip,
    bool verticalFlip,
    int rotation,
    string expectedPixels)
    {
        byte[] sourcePixels =
        [
            1, 0, 0, 255,
        2, 0, 0, 255,
        3, 0, 0, 255,

        4, 0, 0, 255,
        5, 0, 0, 255,
        6, 0, 0, 255
        ];

        byte[] transformedPixels =
            SpritePixelTransformService.Transform(
                sourcePixels,
                3,
                2,
                horizontalFlip,
                verticalFlip,
                rotation,
                out int transformedWidth,
                out int transformedHeight);

        // Remove one pixel from each edge.
        byte[] croppedPixels = SpritePixelTransformService.Crop(
            transformedPixels,
            transformedWidth,
            transformedHeight,
            clipLeft: 1,
            clipTop: 1,
            clipRight: 0,
            clipBottom: 0,
            out int outputWidth,
            out int outputHeight);

        int expectedWidth = rotation is 90 or 270 ? 1 : 2;
        int expectedHeight = rotation is 90 or 270 ? 2 : 1;

        Assert.Equal(expectedWidth, outputWidth);
        Assert.Equal(expectedHeight, outputHeight);

        byte[] expectedPixelValues = expectedPixels
            .Split(',')
            .Select(byte.Parse)
            .ToArray();

        int[] actualPixelValues = Enumerable
            .Range(0, croppedPixels.Length / 4)
            .Select(i => (int)croppedPixels[i * 4])
            .ToArray();

        Assert.Equal(expectedPixelValues.Select(value => (int)value), actualPixelValues);
    }
}