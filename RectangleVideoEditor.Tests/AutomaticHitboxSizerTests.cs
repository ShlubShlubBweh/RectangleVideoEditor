using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor.Tests;

public class AutomaticHitboxSizerTests
{
    private static Hitbox CreateAutomaticHitbox(
        double originX = 0,
        double originY = 0)
    {
        return new Hitbox
        {
            OriginX = originX,
            OriginY = originY,
            BodySizingMode = EffectHitboxBodySizingMode.Automatic
        };
    }

    [Fact]
    public void Update_RectangleCommand_SetsBodyBounds()
    {
        Hitbox hitbox = CreateAutomaticHitbox();

        DrawCommand[] commands =
        {
            new RectangleData
            {
                X = 10,
                Y = 20,
                Width = 30,
                Height = 15
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(10, hitbox.BodyOffsetX);
        Assert.Equal(20, hitbox.BodyOffsetY);
        Assert.Equal(30, hitbox.BodyWidth);
        Assert.Equal(15, hitbox.BodyHeight);
    }

    [Fact]
    public void Update_MultipleRectangleCommands_CombinesTheirBounds()
    {
        Hitbox hitbox = CreateAutomaticHitbox();

        DrawCommand[] commands =
        {
            new RectangleData
            {
                X = 10,
                Y = 20,
                Width = 8,
                Height = 6
            },
            new RectangleData
            {
                X = -2,
                Y = 5,
                Width = 4,
                Height = 3
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(-2, hitbox.BodyOffsetX);
        Assert.Equal(5, hitbox.BodyOffsetY);
        Assert.Equal(20, hitbox.BodyWidth);
        Assert.Equal(21, hitbox.BodyHeight);
    }

    [Fact]
    public void Update_FractionalHitboxOrigin_RoundsBoundsOutward()
    {
        Hitbox hitbox = CreateAutomaticHitbox(
            originX: 10.5,
            originY: 20.25);

        DrawCommand[] commands =
        {
            new RectangleData
            {
                X = 10,
                Y = 20,
                Width = 3,
                Height = 4
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(10, hitbox.BodyOffsetX);
        Assert.Equal(20, hitbox.BodyOffsetY);
        Assert.Equal(3, hitbox.BodyWidth);
        Assert.Equal(4, hitbox.BodyHeight);
    }

    [Theory]
    [InlineData(0, 10, 20, 4, 2)]
    [InlineData(90, 8, 20, 2, 4)]
    [InlineData(180, 6, 18, 4, 2)]
    [InlineData(270, 10, 16, 2, 4)]
    public void Update_RotatedSprite_SetsCorrectBounds(
        int rotation,
        int expectedOffsetX,
        int expectedOffsetY,
        int expectedWidth,
        int expectedHeight)
    {
        Hitbox hitbox = CreateAutomaticHitbox();

        DrawCommand[] commands =
        {
            new SpriteData
            {
                X = 10,
                Y = 20,
                Width = 4,
                Height = 2,
                Rotation = rotation
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(expectedOffsetX, hitbox.BodyOffsetX);
        Assert.Equal(expectedOffsetY, hitbox.BodyOffsetY);
        Assert.Equal(expectedWidth, hitbox.BodyWidth);
        Assert.Equal(expectedHeight, hitbox.BodyHeight);
    }

    [Fact]
    public void Update_SpriteWithCustomRotationOrigin_UsesThatOrigin()
    {
        Hitbox hitbox = CreateAutomaticHitbox();

        DrawCommand[] commands =
        {
            new SpriteData
            {
                X = 10,
                Y = 20,
                Width = 4,
                Height = 2,
                Rotation = 90,
                OriginX = 2,
                OriginY = 1
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(11, hitbox.BodyOffsetX);
        Assert.Equal(19, hitbox.BodyOffsetY);
        Assert.Equal(2, hitbox.BodyWidth);
        Assert.Equal(4, hitbox.BodyHeight);
    }

    [Fact]
    public void Update_EmptyCommands_ProducesZeroSizedBody()
    {
        Hitbox hitbox = CreateAutomaticHitbox();

        hitbox.BodyOffsetX = 5;
        hitbox.BodyOffsetY = -3;
        hitbox.BodyWidth = 20;
        hitbox.BodyHeight = 10;

        AutomaticHitboxSizer.Update(
            hitbox,
            Array.Empty<DrawCommand>());

        Assert.Equal(0, hitbox.BodyOffsetX);
        Assert.Equal(0, hitbox.BodyOffsetY);
        Assert.Equal(0, hitbox.BodyWidth);
        Assert.Equal(0, hitbox.BodyHeight);
    }

    [Fact]
    public void Update_DoesNotModifyOtherHitboxProperties()
    {
        Hitbox hitbox = CreateAutomaticHitbox(
            originX: 12.5,
            originY: -8.25);

        hitbox.Rotation = 90;
        hitbox.HorizontalFlip = true;
        hitbox.VerticalFlip = true;
        hitbox.ClipToBody = true;

        DrawCommand[] commands =
        {
            new RectangleData
            {
                X = 10,
                Y = 20,
                Width = 5,
                Height = 5
            }
        };

        AutomaticHitboxSizer.Update(hitbox, commands);

        Assert.Equal(12.5, hitbox.OriginX);
        Assert.Equal(-8.25, hitbox.OriginY);
        Assert.Equal(90, hitbox.Rotation);
        Assert.True(hitbox.HorizontalFlip);
        Assert.True(hitbox.VerticalFlip);
        Assert.True(hitbox.ClipToBody);
    }

    [Fact]
    public void Update_NonAutomaticHitbox_ThrowsInvalidOperationException()
    {
        Hitbox hitbox = new()
        {
            BodySizingMode = EffectHitboxBodySizingMode.Fixed
        };

        Assert.Throws<InvalidOperationException>(
            () => AutomaticHitboxSizer.Update(
                hitbox,
                Array.Empty<DrawCommand>()));
    }
}