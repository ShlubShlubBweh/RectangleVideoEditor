
using System;
using System.Collections.Generic;
using System.Linq;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Scripting;

namespace RectangleVideoEditor.Processing;

/// <summary>
/// Gathers everything that should be rendered on a given frame.
/// </summary>
public class TimelineFrameGenerator
{
    private readonly LuaFrameGenerator _luaFrameGenerator = new();
    private readonly FrameCombiner _frameCombiner = new();
    private readonly ScriptPackRuntimeCatalog _runtimeCatalog;

    public TimelineFrameGenerator(ScriptPackRuntimeCatalog runtimeCatalog)
    {
        _runtimeCatalog = runtimeCatalog
            ?? throw new ArgumentNullException(nameof(runtimeCatalog));
    }

    public FrameData GenerateFrame(Project project, int frameNumber)
    {
        ArgumentNullException.ThrowIfNull(project);

        // Every timeline effect must belong to an existing track.
        foreach (var timelineEffect in project.TimelineEffects)
        {
            bool trackExists = project.Tracks.Any(track =>
                track.Id == timelineEffect.TrackId
            );

            if (!trackExists)
            {
                throw new InvalidOperationException(
                    $"Could not find track {timelineEffect.TrackId} " +
                    $"for timeline effect {timelineEffect.Id}."
                );
            }
        }

        var generatedFrames = new List<FrameData>();

        foreach (var track in project.Tracks)
        {
            foreach (var timelineEffect in project.TimelineEffects)
            {
                if (timelineEffect.TrackId != track.Id)
                {
                    continue;
                }

                // Is this effect active on the requested frame?
                bool isActive =
                    frameNumber >= timelineEffect.StartFrame &&
                    (long)frameNumber <
                        (long)timelineEffect.StartFrame + timelineEffect.DurationFrames;

                if (!isActive)
                {
                    continue;
                }

                // Find the ScriptPack used by this timeline effect.
                if (!_runtimeCatalog.TryGetPack(
                    timelineEffect.PackId,
                    timelineEffect.PackVersion,
                    out LoadedScriptPackRuntime? currentPackRuntime) ||
                    currentPackRuntime == null)
                {
                    throw new InvalidOperationException(
                        $"Could not find ScriptPack {timelineEffect.PackId} " +
                        $"version {timelineEffect.PackVersion}."
                    );
                }

                // Find the effect script inside that ScriptPack.
                LoadedEffectScript? effectScript =
                    currentPackRuntime.Effects.Effects.Find(effect =>
                        string.Equals(
                            effect.RelativePath,
                            timelineEffect.EffectScriptPath,
                            StringComparison.OrdinalIgnoreCase
                        )
                    );

                if (effectScript == null)
                {
                    throw new InvalidOperationException(
                        $"Could not find effect script '{timelineEffect.EffectScriptPath}' " +
                        $"in ScriptPack {timelineEffect.PackId} version {timelineEffect.PackVersion}."
                    );
                }

                // Calculate elapsed time since this particular effect began.
                double elapsedSeconds =
                    (frameNumber - timelineEffect.StartFrame) /
                    (double)project.FramesPerSecond;

                // Execute the Lua script.
                FrameData generatedFrame = _luaFrameGenerator.GenerateFrame(
                    effectScript.SourceCode,
                    elapsedSeconds,
                    currentPackRuntime.Libraries,
                    _runtimeCatalog,
                    timelineEffect.Parameters
                );

                generatedFrames.Add(generatedFrame);
            }
        }

        // Combine the output of every active effect.
        return _frameCombiner.Combine(generatedFrames.ToArray());

    }
}
