
using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Temporarily runs the application's rendering test.
/// </summary>
public sealed class PreviewTestRunner
{
    private readonly ProjectValidator _validator = new();
    private readonly FrameProcessor _processor = new();
    private readonly ProjectInitializer _projectInitializer = new();
    private readonly SpriteAssetImporter _spriteAssetImporter = new();
    private readonly AnimationAssetImporter _animationAssetImporter = new();

    public (
        Project Project,
        ProcessedFrame Frame,
        ScriptPackRuntimeCatalog RuntimeCatalog
    ) CreateTestFrame(int testFrameNumber = 6)
    {

        // Initialize the temporary project.
        string projectDirectory =
            @"E:\RectangleVideoEditor projects\TestProject";

        var project = new Project
        {
            Paths = _projectInitializer.Initialize(projectDirectory)
        };

        // Import the test sprite.
        string spriteFilePath = Path.Combine(
            projectDirectory,
            "Smiley.png"
        );

        SpriteAsset importedSprite = _spriteAssetImporter.Import(
            spriteFilePath,
            project
        );

        project.SpriteAssets.Add(importedSprite);

        // Import the test animation.
        string animationImagePath = Path.Combine(
            projectDirectory,
            "Animation1.png"
        );

        string animationMetadataPath = Path.Combine(
            projectDirectory,
            "Animation1.json"
        );

        AnimationAsset importedAnimation = _animationAssetImporter.Import(
            animationImagePath,
            animationMetadataPath,
            project
        );

        project.AnimationAssets.Add(importedAnimation);

        Debug.WriteLine(
            $"Imported animation: {importedAnimation.Name} " +
            $"({importedAnimation.PixelWidth}x{importedAnimation.PixelHeight})"
        );

        // Load ScriptPacks and create a test timeline effect.
        ScriptPackRuntimeCatalog runtimeCatalog =
            LoadTestScriptsAndCreateTimeline(project);

        var timelineFrameGenerator = new TimelineFrameGenerator(
            runtimeCatalog
        );

        // Validate the project.
        var errors = _validator.Validate(project);

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Debug.WriteLine(error);
            }

            throw new InvalidOperationException(
                "The test project contains validation errors."
            );
        }

        // Generate a frame using the timeline.
        FrameData sourceFrame = timelineFrameGenerator.GenerateFrame(
            project,
            testFrameNumber
        );

        // Process the generated frame.
        var processedFrame = _processor.Process(
            sourceFrame,
            project
        );

        return (project, processedFrame, runtimeCatalog);
    }

    public ProcessedFrame GeneratePreviewFrame(
        Project project,
        ScriptPackRuntimeCatalog runtimeCatalog,
        int frameNumber = 6)
    {
        // Validate the current project.
        var errors = _validator.Validate(project);

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Debug.WriteLine(error);
            }

            throw new InvalidOperationException(
                "The project contains validation errors."
            );
        }

        // Generate a frame using the current project and its timeline.
        var timelineFrameGenerator = new TimelineFrameGenerator(
            runtimeCatalog
        );

        FrameData sourceFrame = timelineFrameGenerator.GenerateFrame(
            project,
            frameNumber
        );

        // Process the generated frame.
        return _processor.Process(
            sourceFrame,
            project
        );
    }

    private static ScriptPackRuntimeCatalog
    LoadTestScriptsAndCreateTimeline(Project project)
    {
        // Discover ScriptPacks.
        var discoveryService = new ScriptPackDiscoveryService();

        ScriptPackDiscoveryResult result =
            discoveryService.Discover(project.Paths!);

        foreach (var pack in result.Packs)
        {
            Debug.WriteLine($"Pack: {Path.GetFileName(pack.DirectoryPath)}");
            Debug.WriteLine($"Valid: {pack.IsValid}");

            if (pack.Metadata is not null)
            {
                Debug.WriteLine($"Name: {pack.Metadata.Name}");
                Debug.WriteLine($"Version: {pack.Metadata.Version}");
                Debug.WriteLine($"ID: {pack.Metadata.Id}");
            }

            foreach (string error in pack.Errors)
            {
                Debug.WriteLine($"Error: {error}");
            }
        }

        // Resolve ScriptPack dependencies.
        var dependencyResolver = new ScriptPackDependencyResolver();

        ScriptPackResolutionResult resolution =
            dependencyResolver.Resolve(result);

        foreach (var pack in resolution.Packs)
        {
            Debug.WriteLine("--------------------------------");
            Debug.WriteLine(
                $"Pack: {Path.GetFileName(pack.DiscoveredPack.DirectoryPath)}"
            );

            Debug.WriteLine($"Valid: {pack.IsValid}");

            foreach (var dependency in pack.ResolvedDependencies)
            {
                Debug.WriteLine($"Dependency alias: {dependency.Key}");
                Debug.WriteLine(
                    $"Selected pack: {dependency.Value.Metadata?.Name}"
                );
                Debug.WriteLine(
                    $"Selected version: {dependency.Value.Metadata?.Version}"
                );
            }

            foreach (string error in pack.Errors)
            {
                Debug.WriteLine($"Error: {error}");
            }
        }

        // Load ScriptPacks for runtime use.
        var runtimeLoader = new ScriptPackRuntimeLoader();

        ScriptPackRuntimeLoadResult runtimeResult =
            runtimeLoader.Load(resolution);

        ScriptPackRuntimeCatalog runtimeCatalog = runtimeResult.Catalog;

        foreach (string error in runtimeResult.Errors)
        {
            Debug.WriteLine($"Runtime loading error: {error}");
        }

        Debug.WriteLine(
            $"Successfully loaded {runtimeCatalog.Count} ScriptPacks."
        );

        // Find the first successfully loaded ScriptPack containing an effect.
        LoadedScriptPackRuntime? selectedRuntime = null;

        foreach (ResolvedScriptPack resolvedPack in resolution.Packs)
        {
            ScriptPackMetadata? metadata = resolvedPack.Metadata;

            if (metadata == null)
            {
                continue;
            }

            if (!runtimeCatalog.TryGetPack(
                metadata.Id,
                metadata.Version,
                out LoadedScriptPackRuntime? candidateRuntime))
            {
                continue;
            }

            if (candidateRuntime == null ||
                candidateRuntime.Effects.Effects.Count == 0)
            {
                continue;
            }

            selectedRuntime = candidateRuntime;
            break;
        }

        if (selectedRuntime == null)
        {
            throw new InvalidOperationException(
                "No successfully loaded ScriptPack containing an effect was found."
            );
        }

        // Select the first effect in that ScriptPack.
        ScriptPackMetadata selectedMetadata = selectedRuntime.Pack.Metadata
            ?? throw new InvalidOperationException(
                "The selected ScriptPack has no metadata."
            );

        LoadedEffectScript selectedEffect =
            selectedRuntime.Effects.Effects[0];

        Debug.WriteLine(
            $"Effect API version: {selectedEffect.Metadata.ApiVersion}"
        );

        foreach (var slot in selectedEffect.Metadata.AssetSlots)
        {
            Debug.WriteLine(
                $"Asset slot: {slot.Key} | " +
                $"Name: {slot.Value.DisplayName} | " +
                $"Type: {slot.Value.AssetType} | " +
                $"Required: {slot.Value.Required}"
            );
        }

        // Create a new video track
        var videoTrack = new TimelineTrack
        {
            Name = "Video 1",
            Type = TimelineTrackType.Video
        };

        project.Tracks.Add(videoTrack);

        // Create an instance of every parameter declared by the effect.
        var parameterInstances =
            new Dictionary<string, EffectParameterInstance>();

        foreach (var parameter in selectedEffect.Metadata.Parameters)
        {
            parameterInstances.Add(
                parameter.Key,
                EffectParameterInstanceFactory.Create(parameter.Value)
            );
        }

        // Temporary Event parameter test data.
        parameterInstances["blink"].KeyFrames.Add(
            new EffectParameterKeyFrame
            {
                Frame = 3,

                State = new Dictionary<string, object?>
                {
                    ["blinkType"] = "both",
                    ["duration"] = 0.3
                }
            }
        );

        // Temporary Gradual parameter test data.
        parameterInstances["movement"].KeyFrames.Add(
            new EffectParameterKeyFrame
            {
                Frame = 3,

                State = new Dictionary<string, object?>
                {
                    ["x"] = 0.0,
                    ["direction"] = "right",
                    ["visible"] = true
                },

                Interpolation = EffectInterpolationMode.Linear
            }
        );

        parameterInstances["movement"].KeyFrames.Add(
            new EffectParameterKeyFrame
            {
                Frame = 12,

                State = new Dictionary<string, object?>
                {
                    ["x"] = 120.0,
                    ["direction"] = "left",
                    ["visible"] = false
                }
            }
        );

        // Create a test timeline instance.
        project.TimelineEffects.Add(new TimelineEffect
        {
            PackId = selectedMetadata.Id,
            PackVersion = selectedMetadata.Version,
            EffectScriptPath = selectedEffect.RelativePath,

            AssetAssignments = new Dictionary<string, Guid>
            {
                ["heroImage"] = project.SpriteAssets[0].Id,
                ["heroWalk"] = project.AnimationAssets[0].Id
            },

            TrackId = videoTrack.Id,

            StartFrame = 0,
            DurationFrames = 60,

            ParameterInstances = parameterInstances
        });

        Debug.WriteLine(
            $"Created test timeline effect: " +
            $"{selectedMetadata.Name} {selectedMetadata.Version} " +
            $"/ {selectedEffect.RelativePath}"
        );

        return runtimeCatalog;
    }
}
