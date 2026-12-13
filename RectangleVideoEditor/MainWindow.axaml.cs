using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Validation;
using Semver;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    private readonly FrameRenderer _renderer = new();
    private readonly ProjectValidator _validator = new();
    private readonly Project _project = new();
    private readonly FrameProcessor _processor = new();
    private readonly TimelineFrameGenerator _timelineFrameGenerator;
    private readonly ProjectInitializer _projectInitializer = new();
    private readonly SpriteAssetImporter _spriteAssetImporter = new();
    private ScriptPackRuntimeCatalog? _scriptPackRuntimeCatalog;

    public MainWindow()
    {
        InitializeComponent();

        // Initializer the temporary project.
        string projectDirectory = @"E:\RectangleVideoEditor projects\TestProject";

        _project.Paths = _projectInitializer.Initialize(projectDirectory);

        // Import the test sprite.
        string spriteFilePath = Path.Combine(
            projectDirectory,
            "Smiley.png"
        );

        SpriteAsset importedSprite = _spriteAssetImporter.Import(
            spriteFilePath,
            _project
        );

        _project.SpriteAssets.Add(importedSprite);

        // Create a test timeline.
        LoadTestScriptsAndCreateTimeline();

        _timelineFrameGenerator = new TimelineFrameGenerator(
            _scriptPackRuntimeCatalog
                ?? throw new InvalidOperationException(
                    "The ScriptPack runtime catalogue was not initialized."
                )
        );

        // Validate the project.
        var errors = _validator.Validate(_project);

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Debug.WriteLine(error);
            }

            return;
        }

        const int testFrameNumber = 15;

        // Generate frame 0 using the timeline.
        FrameData sourceFrame = _timelineFrameGenerator.GenerateFrame(
            _project,
            testFrameNumber
        );

        // Add a background rectangle.
        sourceFrame.Commands.Add(new RectangleData
        {
            X = 40,
            Y = 40,
            Width = 12,
            Height = 12,
            ColorIndex = 1,
        });

        // Add the test sprite on top of the rectangle.
        sourceFrame.Commands.Add(new SpriteData
        {
            AssetId = _project.SpriteAssets[0].Id,

            X = 44,
            Y = 44,

            SourceX = 0,
            SourceY = 0,

            Width = 32,
            Height = 32,

            AlphaThreshold = 128
        });

        // Process the generated frame.
        var processedFrame = _processor.Process(
            sourceFrame,
            _project
        );

        // Render the processed frame.
        _renderer.Render(
            VideoCanvas,
            processedFrame,
            _project
        );
    }

    private void LoadTestScriptsAndCreateTimeline()
    {

        // Script pack loading test
        var discoveryService = new ScriptPackDiscoveryService();

        ScriptPackDiscoveryResult result =
            discoveryService.Discover(_project.Paths!);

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

        // Semantic version test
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
                Debug.WriteLine(
                    $"Dependency alias: {dependency.Key}"
                );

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

        // Load all ScriptPacks for runtime use.
        var runtimeLoader = new ScriptPackRuntimeLoader();

        ScriptPackRuntimeLoadResult runtimeResult =
            runtimeLoader.Load(resolution);

        // Retain the runtime catalogue.
        _scriptPackRuntimeCatalog = runtimeResult.Catalog;

        // Display loading errors.
        foreach (string error in runtimeResult.Errors)
        {
            Debug.WriteLine($"Runtime loading error: {error}");
        }

        Debug.WriteLine(
            $"Successfully loaded {_scriptPackRuntimeCatalog.Count} ScriptPacks."
        );


        // Find the first successfully loaded ScriptPack that contains an effect.
        LoadedScriptPackRuntime? selectedRuntime = null;

        foreach (ResolvedScriptPack resolvedPack in resolution.Packs)
        {
            ScriptPackMetadata? metadata = resolvedPack.Metadata;

            if (metadata == null)
            {
                continue;
            }

            if (!_scriptPackRuntimeCatalog!.TryGetPack(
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

        // Make sure we found a usable effect.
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

        // Create a timeline instance.
        _project.TimelineEffects.Add(new TimelineEffect
        {
            PackId = selectedMetadata.Id,
            PackVersion = selectedMetadata.Version,
            EffectScriptPath = selectedEffect.RelativePath,

            StartFrame = 0,
            DurationFrames = 60
        });

        Debug.WriteLine(
            $"Created test timeline effect: " +
            $"{selectedMetadata.Name} {selectedMetadata.Version} " +
            $"/ {selectedEffect.RelativePath}"
        );
    }
}