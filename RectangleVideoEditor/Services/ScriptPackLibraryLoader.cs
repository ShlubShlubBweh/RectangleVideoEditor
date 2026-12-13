
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Loads Lua library files from a resolved ScriptPack.
/// </summary>
public class ScriptPackLibraryLoader
{
    public LoadedScriptPackLibraries Load(ResolvedScriptPack pack)
    {
        var result = new LoadedScriptPackLibraries(pack);

        // Do not load libraries from an invalid pack.
        if (!pack.IsValid)
            return result;

        string librariesDirectory = Path.Combine(
            pack.DiscoveredPack.DirectoryPath,
            "Libraries"
        );

        if (!Directory.Exists(librariesDirectory))
        {
            result.Errors.Add(
                $"The Libraries directory does not exist in pack '{pack.Metadata?.Name}'."
            );

            return result;
        }

        string[] files;

        try
        {
            files = Directory.GetFiles(
                librariesDirectory,
                "*.lua",
                SearchOption.AllDirectories
            );
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is UnauthorizedAccessException)
        {
            result.Errors.Add(
                $"Could not enumerate library files: {ex.Message}"
            );

            return result;
        }

        // Sort files to make loading order deterministic.
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        var candidates = new List<LoadedLibraryScript>();

        foreach (string file in files)
        {
            string relativePath = Path.GetRelativePath(
                librariesDirectory,
                file
            );

            string[] pathSegments = relativePath.Split(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            );

            // Remove the .lua extension from the final segment.
            pathSegments[^1] = Path.GetFileNameWithoutExtension(
                pathSegments[^1]
            );

            // Every segment must be a valid Lua identifier.
            bool validNamespace = true;

            foreach (string segment in pathSegments)
            {
                if (!LuaIdentifierValidator.IsValid(segment))
                {
                    validNamespace = false;

                    result.Errors.Add(
                        $"Invalid Lua namespace segment '{segment}' " +
                        $"in library file '{relativePath}'."
                    );
                }
            }

            if (!validNamespace)
                continue;

            candidates.Add(new LoadedLibraryScript
            {
                RelativePath = relativePath.Replace('\\', '/'),
                NamespaceSegments = new List<string>(pathSegments)
            });
        }

        // Detect namespace conflicts.
        var conflictingCandidates = new HashSet<int>();

        for (int i = 0; i < candidates.Count; i++)
        {
            for (int j = i + 1; j < candidates.Count; j++)
            {
                if (PathsConflict(
                    candidates[i].NamespaceSegments,
                    candidates[j].NamespaceSegments))
                {
                    conflictingCandidates.Add(i);
                    conflictingCandidates.Add(j);
                }
            }
        }

        foreach (int index in conflictingCandidates)
        {
            result.Errors.Add(
                $"Library namespace conflict involving " +
                $"'{candidates[index].RelativePath}'."
            );
        }

        // Read the source code of non-conflicting libraries.
        for (int i = 0; i < candidates.Count; i++)
        {
            if (conflictingCandidates.Contains(i))
                continue;

            LoadedLibraryScript library = candidates[i];

            string fullPath = Path.Combine(
                librariesDirectory,
                library.RelativePath.Replace(
                    '/',
                    Path.DirectorySeparatorChar
                )
            );

            try
            {
                library.SourceCode = File.ReadAllText(fullPath);
                result.Libraries.Add(library);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                result.Errors.Add(
                    $"Could not read library '{library.RelativePath}': " +
                    ex.Message
                );
            }
        }

        return result;
    }

    /// <summary>
    /// Determines whether two namespace paths conflict.
    /// A conflict occurs when one path is equal to or a parent of the other.
    /// </summary>
    private static bool PathsConflict(
        List<string> first,
        List<string> second)
    {
        int commonLength = Math.Min(first.Count, second.Count);

        for (int i = 0; i < commonLength; i++)
        {
            if (!string.Equals(
                first[i],
                second[i],
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
