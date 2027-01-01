using RectangleVideoEditor.Models;
using RectangleVideoEditor.Scripting;

namespace RectangleVideoEditor.Tests;

public class LuaEffectMetadataReaderTests
{
    private static EffectScriptMetadata ReadMetadata(string script)
    {
        var discoveredPack = new DiscoveredScriptPack("TestPack");

        var resolvedPack = new ResolvedScriptPack(discoveredPack);

        var loadedLibraries = new LoadedScriptPackLibraries(resolvedPack);

        var reader = new LuaEffectMetadataReader();

        return reader.ReadMetadata(
            script,
            loadedLibraries,
            _ => null
        );
    }

    [Fact]
    public void ReadMetadata_WithoutHitbox_UsesDefaultHitboxConfiguration()
    {
        const string script = """
            return {
                apiVersion = 1
            }
            """;

        EffectScriptMetadata metadata = ReadMetadata(script);

        AssertDefaultHitbox(metadata.Hitbox);
    }

    [Fact]
    public void ReadMetadata_WithEmptyHitbox_UsesDefaultHitboxConfiguration()
    {
        const string script = """
            return {
                apiVersion = 1,
                hitbox = {}
            }
            """;

        EffectScriptMetadata metadata = ReadMetadata(script);

        AssertDefaultHitbox(metadata.Hitbox);
    }

    private static void AssertDefaultHitbox(EffectHitboxMetadata hitbox)
    {
        Assert.Equal(0.0, hitbox.OriginX);
        Assert.Equal(0.0, hitbox.OriginY);

        Assert.Equal(0, hitbox.BodyOffsetX);
        Assert.Equal(0, hitbox.BodyOffsetY);

        Assert.Equal(0, hitbox.BodyWidth);
        Assert.Equal(0, hitbox.BodyHeight);

        Assert.Equal(
            EffectHitboxBodySizingMode.Fixed,
            hitbox.BodySizingMode
        );

        Assert.False(hitbox.RotationEnabled);
        Assert.Equal(0, hitbox.Rotation);

        Assert.False(hitbox.ClippingEnabled);
        Assert.False(hitbox.ClipToBody);
    }

    [Theory]
    [InlineData("fixed", EffectHitboxBodySizingMode.Fixed)]
    [InlineData("resizable", EffectHitboxBodySizingMode.Resizable)]
    [InlineData("automatic", EffectHitboxBodySizingMode.Automatic)]
    public void ReadMetadata_WithBodySizingMode_ReadsCorrectMode(
    string sizingMode,
    EffectHitboxBodySizingMode expectedMode)
    {
        string script = $$"""
        return {
            apiVersion = 1,
            hitbox = {
                bodySizingMode = "{{sizingMode}}"
            }
        }
        """;

        EffectScriptMetadata metadata = ReadMetadata(script);

        Assert.Equal(expectedMode, metadata.Hitbox.BodySizingMode);
    }

    [Fact]
    public void ReadMetadata_WithUnknownBodySizingMode_Throws()
    {
        const string script = """
        return {
            apiVersion = 1,
            hitbox = {
                bodySizingMode = "unknown"
            }
        }
        """;

        Assert.Throws<InvalidOperationException>(
            () => ReadMetadata(script)
        );
    }

    [Fact]
    public void ReadMetadata_WithExplicitHitboxValues_ReadsAllValues()
    {
        const string script = """
        return {
            apiVersion = 1,
            hitbox = {
                originX = 12.5,
                originY = -8.25,

                bodyOffsetX = 4,
                bodyOffsetY = -6,

                bodyWidth = 64,
                bodyHeight = 48,

                bodySizingMode = "resizable",

                rotationEnabled = true,
                rotation = 2,

                clippingEnabled = true,
                clipToBody = true
            }
        }
        """;

        EffectScriptMetadata metadata = ReadMetadata(script);

        EffectHitboxMetadata hitbox = metadata.Hitbox;

        Assert.Equal(12.5, hitbox.OriginX);
        Assert.Equal(-8.25, hitbox.OriginY);

        Assert.Equal(4, hitbox.BodyOffsetX);
        Assert.Equal(-6, hitbox.BodyOffsetY);

        Assert.Equal(64, hitbox.BodyWidth);
        Assert.Equal(48, hitbox.BodyHeight);

        Assert.Equal(
            EffectHitboxBodySizingMode.Resizable,
            hitbox.BodySizingMode
        );

        Assert.True(hitbox.RotationEnabled);
        Assert.Equal(180, hitbox.Rotation);

        Assert.True(hitbox.ClippingEnabled);
        Assert.True(hitbox.ClipToBody);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 90)]
    [InlineData(2, 180)]
    [InlineData(3, 270)]
    [InlineData(4, 0)]
    [InlineData(5, 90)]
    [InlineData(-1, 270)]
    [InlineData(0.9, 0)]
    [InlineData(1.9, 90)]
    public void ReadMetadata_NormalizesHitboxRotation(
    double rotation,
    int expectedRotation)
    {
        string script = $$"""
        return {
            apiVersion = 1,
            hitbox = {
                rotationEnabled = true,
                rotation = {{rotation}}
            }
        }
        """;

        var metadata = ReadMetadata(script);

        Assert.Equal(expectedRotation, metadata.Hitbox.Rotation);
    }

    [Fact]
    public void ReadMetadata_ReadsHitboxFlipSettings()
    {
        const string script = """
        return {
            apiVersion = 1,
            hitbox = {
                horizontalFlipEnabled = true,
                horizontalFlip = true,
                verticalFlipEnabled = true,
                verticalFlip = true
            }
        }
        """;

        var metadata = ReadMetadata(script);
        var hitbox = metadata.Hitbox;

        Assert.True(hitbox.HorizontalFlipEnabled);
        Assert.True(hitbox.HorizontalFlip);
        Assert.True(hitbox.VerticalFlipEnabled);
        Assert.True(hitbox.VerticalFlip);
    }
}