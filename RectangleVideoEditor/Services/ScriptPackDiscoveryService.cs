
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Discovers and validates script packs installed in a project.
/// </summary>
public class ScriptPackDiscoveryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false
    };

    public ScriptPackDiscoveryResult Discover(ProjectPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var result = new ScriptPackDiscoveryResult();

        string scriptpacksDirectory = paths.ScriptpacksDirectory;

        if (!Directory.Exists(scriptpacksDirectory))
        {
            result.Errors.Add(
                $"The Scriptpacks directory does not exist: {scriptpacksDirectory}"
            );

            return result;
        }

        string[] packDirectories;

        try
        {
            packDirectories = Directory.GetDirectories(scriptpacksDirectory)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException)
        {
            result.Errors.Add(
                $"Could not read the Scriptpacks directory: {exception.Message}"
            );

            return result;
        }

        // Inspect every immediate subdirectory as a potential script pack.
        foreach (string directory in packDirectories)
        {
            var pack = new DiscoveredScriptPack(directory);

            InspectPack(pack);

            result.Packs.Add(pack);
        }

        DetectDuplicateInstances(result);

        return result;
    }

    private static void InspectPack(DiscoveredScriptPack pack)
    {
        string metadataPath = Path.Combine(
            pack.DirectoryPath,
            "metadata.json"
        );

        string effectsPath = Path.Combine(
            pack.DirectoryPath,
            "Effects"
        );

        string librariesPath = Path.Combine(
            pack.DirectoryPath,
            "Libraries"
        );

        if (!File.Exists(metadataPath))
        {
            pack.Errors.Add("The pack is missing its metadata.json file.");
        }
        else
        {
            LoadMetadata(pack, metadataPath);
        }

        if (!Directory.Exists(effectsPath))
        {
            pack.Errors.Add("The pack is missing its Effects directory.");
        }

        if (!Directory.Exists(librariesPath))
        {
            pack.Errors.Add("The pack is missing its Libraries directory.");
        }
    }

    private static void LoadMetadata(
        DiscoveredScriptPack pack,
        string metadataPath)
    {
        try
        {
            string json = File.ReadAllText(metadataPath);

            pack.Metadata =
                JsonSerializer.Deserialize<ScriptPackMetadata>(
                    json,
                    JsonOptions
                );

            var validationErrors =
                ScriptPackMetadataValidator.Validate(pack.Metadata);

            pack.Errors.AddRange(validationErrors);
        }
        catch (JsonException exception)
        {
            pack.Errors.Add(
                $"The metadata.json file contains invalid JSON: {exception.Message}"
            );
        }
        catch (IOException exception)
        {
            pack.Errors.Add(
                $"Could not read metadata.json: {exception.Message}"
            );
        }
        catch (UnauthorizedAccessException exception)
        {
            pack.Errors.Add(
                $"Access to metadata.json was denied: {exception.Message}"
            );
        }
    }


    private static void DetectDuplicateInstances(
        ScriptPackDiscoveryResult result)
    {
        var packsGroupedById = result.Packs
            .Where(pack =>
                pack.Metadata is not null &&
                pack.Metadata.Id != Guid.Empty &&
                SemanticVersionUtility.TryParse(
                    pack.Metadata.Version,
                    out _
                ))
            .GroupBy(pack => pack.Metadata!.Id);

        foreach (var group in packsGroupedById)
        {
            var packs = group.ToList();

            var duplicates = new HashSet<DiscoveredScriptPack>();

            for (int i = 0; i < packs.Count; i++)
            {
                for (int j = i + 1; j < packs.Count; j++)
                {
                    SemanticVersionUtility.TryParse(
                        packs[i].Metadata!.Version,
                        out var firstVersion
                    );

                    SemanticVersionUtility.TryParse(
                        packs[j].Metadata!.Version,
                        out var secondVersion
                    );

                    if (SemanticVersionUtility.HaveSamePrecedence(
                        firstVersion!,
                        secondVersion!))
                    {
                        duplicates.Add(packs[i]);
                        duplicates.Add(packs[j]);
                    }
                }
            }

            foreach (var pack in duplicates)
            {
                pack.Errors.Add(
                    $"Another installed pack has the same ID and version " +
                    $"({group.Key}, {pack.Metadata!.Version})."
                );
            }
        }
    }
}
