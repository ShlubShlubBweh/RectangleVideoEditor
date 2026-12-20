
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Scripting;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Loads effect scripts from a ScriptPack.
/// </summary>
public class ScriptPackEffectLoader
{
    public LoadedScriptPackEffects Load(
        ResolvedScriptPack pack,
        LoadedScriptPackLibraries currentPackLibraries,
        Func<ResolvedScriptPack, LoadedScriptPackLibraries?> getLibraries)
    {
        ArgumentNullException.ThrowIfNull(pack);

        var result = new LoadedScriptPackEffects(pack);
        var metadataReader = new LuaEffectMetadataReader();

        if (!pack.IsValid)
        {
            result.Errors.Add(
                "Cannot load effects because the ScriptPack is invalid."
            );

            return result;
        }

        string effectsDirectory = Path.Combine(
            pack.DiscoveredPack.DirectoryPath,
            "Effects"
        );

        if (!Directory.Exists(effectsDirectory))
        {
            result.Errors.Add(
                $"Effects directory does not exist: {effectsDirectory}"
            );

            return result;
        }

        try
        {
            var files = Directory
                .EnumerateFiles(
                    effectsDirectory,
                    "*.lua",
                    SearchOption.AllDirectories
                )
                .OrderBy(
                    path => path,
                    StringComparer.OrdinalIgnoreCase
                );

            var knownPaths = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            foreach (string filePath in files)
            {
                string relativePath = Path
                    .GetRelativePath(effectsDirectory, filePath)
                    .Replace('\\', '/');

                if (!knownPaths.Add(relativePath))
                {
                    result.Errors.Add(
                        $"Duplicate effect script path: {relativePath}"
                    );

                    continue;
                }

                try
                {
                    string sourceCode = File.ReadAllText(filePath);

                    // Retrieve and validate metadata exactly once.
                    EffectScriptMetadata metadata =
                        metadataReader.ReadMetadata(
                            sourceCode,
                            currentPackLibraries,
                            getLibraries
                        );

                    var effect = new LoadedEffectScript(
                        pack,
                        relativePath,
                        sourceCode,
                        metadata
                    );

                    result.Effects.Add(effect);
                }
                catch (IOException exception)
                {
                    result.Errors.Add(
                        $"Could not read effect script '{relativePath}': {exception.Message}"
                    );
                }
                catch (UnauthorizedAccessException exception)
                {
                    result.Errors.Add(
                        $"Access denied when reading effect script '{relativePath}': {exception.Message}"
                    );
                }
                catch (Exception exception)
                {
                    result.Errors.Add(
                        $"Could not load effect script '{relativePath}': {exception.Message}"
                    );
                }
            }
        }
        catch (IOException exception)
        {
            result.Errors.Add(
                $"Could not enumerate effect scripts: {exception.Message}"
            );
        }
        catch (UnauthorizedAccessException exception)
        {
            result.Errors.Add(
                $"Access denied when enumerating effect scripts: {exception.Message}"
            );
        }

        return result;
    }
}
