using RectangleVideoEditor.Models;
using RectangleVideoEditor.Rendering;

namespace RectangleVideoEditor.Tests;

[CollectionDefinition("Avalonia", DisableParallelization = true)]
public class AvaloniaTestCollection
{
}

[Collection("Avalonia")]
public class SpriteRendererTests : IClassFixture<AvaloniaTestEnvironment>
{
    [Fact]
    public void CreateBitmap_AppliesHitboxRotationAndOutputClipping()
    {
        // Arrange: create a 3x2 PNG image.
        var asset = new SpriteAsset
        {
            PixelWidth = 3,
            PixelHeight = 2,
            PngData = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAYAAACddGYaAAAAF0lEQVR4nGP4z8DwHwwZ/v8HIyABZgEAqm8O8tH19KMAAAAASUVORK5CYII="
            )
        };

        var sprite = new SpriteData
        {
            SourceX = 0,
            SourceY = 0,
            Width = 3,
            Height = 2,

            Rotation = 0,
            HitboxRotation = 90,

            OutputClipLeft = 1,
            OutputClipTop = 1,
            OutputClipRight = 0,
            OutputClipBottom = 1
        };

        // Act.
        using var bitmap = new SpriteRenderer().CreateBitmap(
            sprite,
            asset
        );

        // Assert.
        Assert.Equal(1, bitmap.PixelSize.Width);
        Assert.Equal(1, bitmap.PixelSize.Height);
    }
}