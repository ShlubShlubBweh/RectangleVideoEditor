
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor.Tests;

public class HitboxInstanceFactoryTests
{
    [Fact]
    public void Create_CopiesAllMetadataValues()
    {
        var metadata = new EffectHitboxMetadata
        {
            OriginX = 12.5,
            OriginY = -8.25,

            BodyOffsetX = 3,
            BodyOffsetY = -4,
            BodyWidth = 32,
            BodyHeight = 24,

            BodySizingMode = EffectHitboxBodySizingMode.Resizable,

            Rotation = 90,

            HorizontalFlip = true,
            VerticalFlip = false,

            ClipToBody = true
        };

        Hitbox hitbox = HitboxInstanceFactory.Create(metadata);

        Assert.Equal(12.5, hitbox.OriginX);
        Assert.Equal(-8.25, hitbox.OriginY);

        Assert.Equal(3, hitbox.BodyOffsetX);
        Assert.Equal(-4, hitbox.BodyOffsetY);
        Assert.Equal(32, hitbox.BodyWidth);
        Assert.Equal(24, hitbox.BodyHeight);

        Assert.Equal(
            EffectHitboxBodySizingMode.Resizable,
            hitbox.BodySizingMode
        );

        Assert.Equal(90, hitbox.Rotation);

        Assert.True(hitbox.HorizontalFlip);
        Assert.False(hitbox.VerticalFlip);

        Assert.True(hitbox.ClipToBody);
    }

    [Theory]
    [InlineData(EffectHitboxBodySizingMode.Fixed)]
    [InlineData(EffectHitboxBodySizingMode.Resizable)]
    [InlineData(EffectHitboxBodySizingMode.Automatic)]
    public void Create_PreservesBodySizingMode(
        EffectHitboxBodySizingMode sizingMode)
    {
        var metadata = new EffectHitboxMetadata
        {
            BodySizingMode = sizingMode
        };

        Hitbox hitbox = HitboxInstanceFactory.Create(metadata);

        Assert.Equal(sizingMode, hitbox.BodySizingMode);
    }

    [Fact]
    public void Create_NullMetadata_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => HitboxInstanceFactory.Create(null!)
        );
    }
}
