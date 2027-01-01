
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Scripting;

namespace RectangleVideoEditor.Tests;

public class LuaFrameGeneratorTests
{
    [Fact]
    public void GenerateFrame_ExposesHitboxConfigurationToLua()
    {
        var hitbox = new Hitbox
        {
            OriginX = 12.5,
            OriginY = 24.75,
            BodySizingMode = EffectHitboxBodySizingMode.Resizable,
            BodyOffsetX = -3,
            BodyOffsetY = 5,
            BodyWidth = 32,
            BodyHeight = 48,
            Rotation = 90,
            HorizontalFlip = true,
            VerticalFlip = false,
            ClipToBody = true
        };

        var context = new EffectDrawContext
        {
            Hitbox = hitbox
        };

        string script = """
            function skare.draw(elapsedSeconds, parameters, assets, context)
                local hitbox = context.hitbox

                assert(hitbox ~= nil)
                assert(hitbox.originX == 12.5)
                assert(hitbox.originY == 24.75)

                assert(hitbox.bodySizingMode == "resizable")
                assert(hitbox.bodyOffsetX == -3)
                assert(hitbox.bodyOffsetY == 5)
                assert(hitbox.bodyWidth == 32)
                assert(hitbox.bodyHeight == 48)

                assert(hitbox.rotation == 90)
                assert(hitbox.horizontalFlip == true)
                assert(hitbox.verticalFlip == false)
                assert(hitbox.clipToBody == true)

                return {}
            end
            """;

        FrameData frame = GenerateFrame(script, context);

        Assert.Empty(frame.Commands);
    }

    [Fact]
    public void GenerateFrame_AutomaticHitboxSizing_ExposesNilDimensions()
    {
        var hitbox = new Hitbox
        {
            OriginX = 10,
            OriginY = 20,
            BodySizingMode = EffectHitboxBodySizingMode.Automatic,
            BodyOffsetX = -2,
            BodyOffsetY = 4
        };

        var context = new EffectDrawContext
        {
            Hitbox = hitbox
        };

        string script = """
            function skare.draw(elapsedSeconds, parameters, assets, context)
                local hitbox = context.hitbox

                assert(hitbox ~= nil)
                assert(hitbox.bodySizingMode == "automatic")

                assert(hitbox.bodyWidth == nil)
                assert(hitbox.bodyHeight == nil)

                assert(hitbox.originX == 10)
                assert(hitbox.originY == 20)
                assert(hitbox.bodyOffsetX == -2)
                assert(hitbox.bodyOffsetY == 4)

                return {}
            end
            """;

        FrameData frame = GenerateFrame(script, context);

        Assert.Empty(frame.Commands);
    }

    private static FrameData GenerateFrame(
        string script,
        EffectDrawContext context)
    {
        var discoveredPack = new DiscoveredScriptPack("TestPack");
        var resolvedPack = new ResolvedScriptPack(discoveredPack);

        var libraries = new LoadedScriptPackLibraries(resolvedPack);
        var runtimeCatalog = new ScriptPackRuntimeCatalog();

        var generator = new LuaFrameGenerator();

        return generator.GenerateFrame(
            script,
            0,
            libraries,
            runtimeCatalog,
            null,
            null,
            context
        );
    }
}
