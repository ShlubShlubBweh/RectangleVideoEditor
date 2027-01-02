using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using Xunit;

namespace RectangleVideoEditor.Tests;

public class FrameCombinerTests
{
    [Fact]
    public void Combine_Sprite_PreservesHitboxOutputClipping()
    {
        var sprite = new SpriteData
        {
            AssetId = Guid.NewGuid(),

            X = 10,
            Y = 20,

            Width = 8,
            Height = 6,

            OutputClipLeft = 1,
            OutputClipTop = 2,
            OutputClipRight = 3,
            OutputClipBottom = 1
        };

        var frame = new FrameData();
        frame.Commands.Add(sprite);

        FrameData result = new FrameCombiner().Combine(frame);

        Assert.Single(result.Commands);

        var combinedSprite = Assert.IsType<SpriteData>(
            result.Commands[0]);

        Assert.Equal(1, combinedSprite.OutputClipLeft);
        Assert.Equal(2, combinedSprite.OutputClipTop);
        Assert.Equal(3, combinedSprite.OutputClipRight);
        Assert.Equal(1, combinedSprite.OutputClipBottom);
    }
}