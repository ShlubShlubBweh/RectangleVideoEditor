using System;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;

namespace RectangleVideoEditor.Tests;

public class TimelineFrameGeneratorTests
{
    [Fact]
    public void GenerateFrame_AutomaticHitboxSizing_UpdatesBoundsForEachFrame()
    {
        // Arrange a minimal ScriptPack runtime.
        var discoveredPack = new DiscoveredScriptPack("TestPack")
        {
            Metadata = new ScriptPackMetadata
            {
                Id = Guid.NewGuid(),
                Name = "TestPack",
                Version = "1.0.0"
            }
        };

        var resolvedPack = new ResolvedScriptPack(discoveredPack);
        var libraries = new LoadedScriptPackLibraries(resolvedPack);
        var effects = new LoadedScriptPackEffects(resolvedPack);

        string script = """
            local function createRectangle(x, y, width, height)
                return {
                    skareType = "rectangle",
                    x = x,
                    y = y,
                    width = width,
                    height = height,
                    colorIndex = 1
                }
            end

            function skare.draw(elapsedSeconds, parameters, assets, context)
                local hitbox = context.hitbox

                assert(hitbox.bodySizingMode == "automatic")
                assert(hitbox.bodyWidth == nil)
                assert(hitbox.bodyHeight == nil)

                if context.effectFrame == 0 then
                    return {
                        createRectangle(5, 7, 20, 10)
                    }
                end

                return {
                    createRectangle(5, 7, 30, 15)
                }
            end
            """;

        const string effectPath = "Effects/AutomaticHitboxTest.lua";

        effects.Effects.Add(
            new LoadedEffectScript(
                resolvedPack,
                effectPath,
                script,
                new EffectScriptMetadata()
            )
        );

        var runtime = new LoadedScriptPackRuntime(
            resolvedPack,
            libraries,
            effects
        );

        var runtimeCatalog = new ScriptPackRuntimeCatalog();
        runtimeCatalog.Add(runtime);

        // Arrange the project and its timeline effect.
        var project = new Project();

        var track = new TimelineTrack();
        project.Tracks.Add(track);

        var hitbox = new Hitbox
        {
            BodySizingMode = EffectHitboxBodySizingMode.Automatic,
            ClipToBody = true
        };

        var timelineEffect = new TimelineEffect
        {
            TrackId = track.Id,
            PackId = discoveredPack.Metadata.Id,
            PackVersion = discoveredPack.Metadata.Version,
            EffectScriptPath = effectPath,
            StartFrame = 0,
            DurationFrames = 2,
            Hitbox = hitbox
        };

        project.TimelineEffects.Add(timelineEffect);

        var generator = new TimelineFrameGenerator(runtimeCatalog);

        // Act: generate the first frame.
        FrameData firstFrame = generator.GenerateFrame(project, 0);

        // Assert: the hitbox matches the first frame's drawing.
        Assert.Single(firstFrame.Commands);

        Assert.Equal(5, hitbox.BodyOffsetX);
        Assert.Equal(7, hitbox.BodyOffsetY);
        Assert.Equal(20, hitbox.BodyWidth);
        Assert.Equal(10, hitbox.BodyHeight);

        Assert.True(hitbox.ClipToBody);

        // Act: generate the second frame using the same effect instance.
        FrameData secondFrame = generator.GenerateFrame(project, 1);

        // Assert: the hitbox has been recalculated from the new drawing.
        Assert.Single(secondFrame.Commands);

        Assert.Equal(5, hitbox.BodyOffsetX);
        Assert.Equal(7, hitbox.BodyOffsetY);
        Assert.Equal(30, hitbox.BodyWidth);
        Assert.Equal(15, hitbox.BodyHeight);

        Assert.True(hitbox.ClipToBody);
    }
}