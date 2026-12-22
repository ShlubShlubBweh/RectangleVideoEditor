using System;
using System.Diagnostics;
using System.IO;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

public sealed class ScriptPackRuntimeService
{
    public ScriptPackRuntimeCatalog LoadRuntimeCatalog(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        ProjectPaths projectPaths = project.Paths
            ?? throw new InvalidOperationException(
                "The project has not been initialized."
            );

        // Discover ScriptPacks.
        var discoveryService = new ScriptPackDiscoveryService();

        ScriptPackDiscoveryResult result =
            discoveryService.Discover(projectPaths);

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