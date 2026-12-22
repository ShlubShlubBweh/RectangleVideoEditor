
using System;
using System.Diagnostics;
using System.IO;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Temporarily runs the application's rendering test.
/// </summary>
public sealed class PreviewService
{
    private readonly ProjectValidator _validator = new();
    private readonly FrameProcessor _processor = new();
    private readonly ProjectInitializer _projectInitializer = new();

    public (
        Project Project,
        ProcessedFrame Frame,
        ScriptPackRuntimeCatalog RuntimeCatalog
    ) CreateInitialPreview(int testFrameNumber = 6)
    {

        // Initialize the temporary project.
        string projectDirectory =
            @"E:\RectangleVideoEditor projects\TestProject";

        var project = new Project
        {
            Paths = _projectInitializer.Initialize(projectDirectory)
        };

        // Load ScriptPacks for runtime use.
        ScriptPackRuntimeCatalog runtimeCatalog =
            LoadRuntimeCatalog(project);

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
    LoadRuntimeCatalog(Project project)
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

        return runtimeCatalog;
    }
}
