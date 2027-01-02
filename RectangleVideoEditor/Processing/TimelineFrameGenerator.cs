
using System;
using System.Collections.Generic;
using System.Linq;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Scripting;
using RectangleVideoEditor.Services;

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

                System.Diagnostics.Debug.WriteLine(
    $"Preview frame: {frameNumber}"
);

                System.Diagnostics.Debug.WriteLine(
                    $"Effect ID: {timelineEffect.Id}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Effect start: {timelineEffect.StartFrame}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Effect duration: {timelineEffect.DurationFrames}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Effect active: {isActive}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Parameter instances: {timelineEffect.ParameterInstances.Count}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Runtime ScriptPacks: {_runtimeCatalog.Count}"
                );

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
                    currentPackRuntime.EffectCatalog.Effects.Find(effect =>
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

                System.Diagnostics.Debug.WriteLine(
                    $"Effect script found: {effectScript.RelativePath}"
                );

                System.Diagnostics.Debug.WriteLine(
                    $"Declared parameters: {effectScript.Metadata.Parameters.Count}"
                );

                // Calculate elapsed time since this particular effect began.
                double elapsedSeconds =
                    (frameNumber - timelineEffect.StartFrame) /
                    (double)project.FramesPerSecond;
                
                // Calculate the frame number relative to the start of this effect.
                int effectFrame = frameNumber - timelineEffect.StartFrame;

                // Gather project and timeline information for the effect script.
                var context = new EffectDrawContext
                {
                    Fps = project.FramesPerSecond,
                    CanvasWidth = project.Width,
                    CanvasHeight = project.Height,
                    CurrentFrame = frameNumber,
                    EffectFrame = effectFrame,
                    Colors = project.Palette.PaletteColors.ToArray(),
                    Hitbox = timelineEffect.Hitbox
                };

                // Evaluate every parameter declared by this effect.
                var evaluatedParameters =
                    new Dictionary<string, EvaluatedEffectParameter>();

                foreach (var parameter in effectScript.Metadata.Parameters)
                {
                    string parameterName = parameter.Key;
                    EffectParameterMetadata parameterMetadata = parameter.Value;

                    if (!timelineEffect.ParameterInstances.TryGetValue(
                        parameterName,
                        out EffectParameterInstance? parameterInstance))
                    {
                        throw new InvalidOperationException(
                            $"Timeline effect {timelineEffect.Id} has no instance "
                            + $"for parameter '{parameterName}'."
                        );
                    }

                    EvaluatedEffectParameter evaluatedParameter =
                        EffectParameterEvaluator.Evaluate(
                            parameterMetadata,
                            parameterInstance,
                            effectFrame,
                            project.FramesPerSecond
                        );

                    evaluatedParameters.Add(
                        parameterName,
                        evaluatedParameter
                    );
                }

                System.Diagnostics.Debug.WriteLine(
                    $"Evaluated parameters: {evaluatedParameters.Count}"
                );

                // Resolve the assets assigned to this timeline effect.
                var assignedAssets = new Dictionary<string, SpriteAsset>();

                // An effect is ready to execute only when all required asset slots are assigned.
                bool areRequiredAssetsAssigned = true;

                // An effect cannot assign an asset to a slot it hasn't declared.
                foreach (var assignment in timelineEffect.AssetAssignments)
                {
                    if (!effectScript.Metadata.AssetSlots.ContainsKey(assignment.Key))
                    {
                        throw new InvalidOperationException(
                            $"Asset slot '{assignment.Key}' is not declared by " +
                            $"effect '{timelineEffect.EffectScriptPath}'."
                        );
                    }
                }

                // Resolve each declared image slot.
                foreach (var slot in effectScript.Metadata.AssetSlots)
                {
                    string slotName = slot.Key;
                    EffectAssetSlotMetadata slotMetadata = slot.Value;

                    // Resolve animation asset slots.
                    if (slotMetadata.AssetType == "animation")
                    {
                        // Check whether an animation has been assigned.
                        if (!timelineEffect.AssetAssignments.TryGetValue(
                            slotName,
                            out Guid animationAssetId))
                        {
                            if (slotMetadata.Required)
                            {
                                areRequiredAssetsAssigned = false;
                            }

                            continue;
                        }

                        // Find the assigned animation in the project.
                        AnimationAsset? animationAsset = project.AnimationAssets.Find(asset =>
                            asset.Id == animationAssetId
                        );

                        if (animationAsset == null)
                        {
                            throw new InvalidOperationException(
                                $"Could not find animation asset {animationAssetId} assigned to slot '{slotName}'."
                            );
                        }

                        assignedAssets.Add(slotName, animationAsset);

                        continue;
                    }

                    if (slotMetadata.AssetType != "image")
                    {
                        throw new InvalidOperationException(
                            $"Asset slot '{slotName}' has unsupported asset type " +
                            $"'{slotMetadata.AssetType}'."
                        );
                    }

                    if (!timelineEffect.AssetAssignments.TryGetValue(
                        slotName,
                        out Guid assetId))
                    {
                        if (slotMetadata.Required)
                        {
                            areRequiredAssetsAssigned = false;
                        }

                        continue;
                    }

                    // Find the assigned asset in the project.
                    SpriteAsset? spriteAsset = project.SpriteAssets.Find(asset =>
                        asset.Id == assetId
                    );

                    if (spriteAsset == null)
                    {
                        throw new InvalidOperationException(
                            $"Could not find image asset {assetId} assigned to slot '{slotName}'."
                        );
                    }

                    assignedAssets.Add(slotName, spriteAsset);
                }

                // Do not execute an effect while any required asset slot is empty.
                if (!areRequiredAssetsAssigned)
                {
                    continue;
                }

                // Execute the Lua script.
                FrameData generatedFrame = _luaFrameGenerator.GenerateFrame(
                    effectScript.SourceCode,
                    elapsedSeconds,
                    currentPackRuntime.Libraries,
                    _runtimeCatalog,
                    evaluatedParameters,
                    assignedAssets,
                    context
                );

                // Clip sprite source regions to their asset boundaries
                // before calculating automatic hitbox dimensions.
                for (int i = generatedFrame.Commands.Count - 1; i >= 0; i--)
                {
                    if (generatedFrame.Commands[i] is not SpriteData sprite)
                        continue;

                    SpriteData? clippedSprite =
                        SpriteAssetClipper.ClipToAsset(sprite, project);

                    if (clippedSprite == null)
                    {
                        generatedFrame.Commands.RemoveAt(i);
                    }
                    else
                    {
                        generatedFrame.Commands[i] = clippedSprite;
                    }
                }

                // Automatically calculate the hitbox body from the generated drawing commands.
                if (timelineEffect.Hitbox.BodySizingMode ==
                    EffectHitboxBodySizingMode.Automatic)
                {
                    AutomaticHitboxSizer.Update(
                        timelineEffect.Hitbox,
                        generatedFrame.Commands
                    );
                }

                // Transform drawing commands using this effect's hitbox.
                for (int i = generatedFrame.Commands.Count - 1; i >= 0; i--)
                {
                    switch (generatedFrame.Commands[i])
                    {
                        case RectangleData rectangle:
                            {
                                RectangleData? transformedRectangle =
                                    HitboxTransformService.TransformAndClipRectangle(
                                        rectangle,
                                        timelineEffect.Hitbox
                                    );

                                if (transformedRectangle == null)
                                {
                                    // Completely invisible rectangles do not need to be retained.
                                    generatedFrame.Commands.RemoveAt(i);
                                }
                                else
                                {
                                    generatedFrame.Commands[i] = transformedRectangle;
                                }

                                break;
                            }

                        case SpriteData sprite:
                            {
                                SpriteData transformedSprite =
                                    HitboxTransformService.TransformSprite(
                                        sprite,
                                        timelineEffect.Hitbox
                                    );

                                var clipping =
                                    HitboxTransformService.GetSpriteOutputClip(
                                        transformedSprite,
                                        timelineEffect.Hitbox
                                    );

                                if (clipping == null)
                                {
                                    // Completely invisible sprites do not need to be retained.
                                    generatedFrame.Commands.RemoveAt(i);
                                    break;
                                }

                                transformedSprite.OutputClipLeft = clipping.Value.Left;
                                transformedSprite.OutputClipTop = clipping.Value.Top;
                                transformedSprite.OutputClipRight = clipping.Value.Right;
                                transformedSprite.OutputClipBottom = clipping.Value.Bottom;

                                generatedFrame.Commands[i] = transformedSprite;

                                break;
                            }
                    }
                }

                System.Diagnostics.Debug.WriteLine(
                    $"Generated drawing commands: {generatedFrame.Commands.Count}"
                );

                generatedFrames.Add(generatedFrame);
            }
        }

        // Combine the output of every active effect.
        return _frameCombiner.Combine(generatedFrames.ToArray());

    }
}
