
using System;
using System.Collections.Generic;
using System.Linq;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Loads the runtime contents of resolved ScriptPacks.
/// </summary>
public class ScriptPackRuntimeLoader
{
    private readonly ScriptPackLibraryLoader _libraryLoader = new();
    private readonly ScriptPackEffectLoader _effectLoader = new();

    public ScriptPackRuntimeLoadResult Load(
        ScriptPackResolutionResult resolution)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        var result = new ScriptPackRuntimeLoadResult();

        // Preserve errors already reported during dependency resolution.
        result.Errors.AddRange(resolution.Errors);


        // First pass: load the libraries of every valid ScriptPack.
        var loadedLibraries =
            new Dictionary<ResolvedScriptPack, LoadedScriptPackLibraries>();

        foreach (ResolvedScriptPack pack in resolution.Packs)
        {
            if (!pack.IsValid)
            {
                foreach (string error in pack.Errors)
                {
                    result.Errors.Add(
                        $"ScriptPack '{pack.Metadata?.Name ?? "Unknown"}': {error}"
                    );
                }

                continue;
            }

            LoadedScriptPackLibraries libraries =
                _libraryLoader.Load(pack);

            loadedLibraries.Add(pack, libraries);

            if (!libraries.IsValid)
            {
                foreach (string error in libraries.Errors)
                {
                    result.Errors.Add(
                        $"Libraries in '{pack.Metadata!.Name}': {error}"
                    );
                }
            }
        }

        // Second pass: load effects using the complete library collection.
        var loadedPacks =
            new Dictionary<ResolvedScriptPack,
                (LoadedScriptPackLibraries Libraries,
                 LoadedScriptPackEffects Effects)>();

        foreach (var entry in loadedLibraries)
        {
            ResolvedScriptPack pack = entry.Key;
            LoadedScriptPackLibraries libraries = entry.Value;

            // Effects cannot be loaded if their own pack's libraries are invalid.
            if (!libraries.IsValid)
                continue;

            LoadedScriptPackEffects effects =
                _effectLoader.Load(
                    pack,
                    libraries,
                    resolvedDependency =>
                        loadedLibraries.TryGetValue(
                            resolvedDependency,
                            out LoadedScriptPackLibraries? dependencyLibraries
                        )
                            ? dependencyLibraries
                            : null
                );

            if (!effects.IsValid)
            {
                foreach (string error in effects.Errors)
                {
                    result.Errors.Add(
                        $"Effects in '{pack.Metadata!.Name}': {error}"
                    );
                }
            }

            if (effects.IsValid)
            {
                loadedPacks.Add(pack, (libraries, effects));
            }
        }


        // Second pass: determine which packs are runtime-usable.
        var runtimeUsablePacks =
            new HashSet<ResolvedScriptPack>(loadedPacks.Keys);

        bool changesMade;

        do
        {
            changesMade = false;

            foreach (ResolvedScriptPack pack in loadedPacks.Keys)
            {
                if (!runtimeUsablePacks.Contains(pack))
                    continue;

                bool hasInvalidDependency =
                    pack.ResolvedDependencies.Values.Any(
                        dependency => !runtimeUsablePacks.Contains(dependency)
                    );

                if (hasInvalidDependency)
                {
                    runtimeUsablePacks.Remove(pack);
                    changesMade = true;
                }
            }
        }
        while (changesMade);


        // Report dependencies that prevented packs from being loaded.
        // Visit dependencies before their dependents.
        var reportedPacks = new List<ResolvedScriptPack>();
        var visitedPacks = new HashSet<ResolvedScriptPack>();

        void VisitDependenciesFirst(ResolvedScriptPack pack)
        {
            if (!visitedPacks.Add(pack))
                return;

            foreach (ResolvedScriptPack dependency in
                pack.ResolvedDependencies.Values
                    .Where(loadedPacks.ContainsKey)
                    .OrderBy(
                        dependency => dependency.Metadata?.Name,
                        StringComparer.OrdinalIgnoreCase))
            {
                VisitDependenciesFirst(dependency);
            }

            reportedPacks.Add(pack);
        }

        foreach (ResolvedScriptPack pack in loadedPacks.Keys)
        {
            VisitDependenciesFirst(pack);
        }

        foreach (ResolvedScriptPack pack in reportedPacks)
        {
            if (runtimeUsablePacks.Contains(pack))
                continue;

            foreach (var dependency in pack.ResolvedDependencies)
            {
                if (!runtimeUsablePacks.Contains(dependency.Value))
                {
                    result.Errors.Add(
                        $"ScriptPack '{pack.Metadata!.Name}' cannot be loaded " +
                        $"because dependency '{dependency.Key}' " +
                        $"('{dependency.Value.Metadata?.Name ?? "Unknown"}') " +
                        "is not runtime-usable."
                    );
                }
            }
        }


        // Finally, register only runtime-usable packs.
        foreach (ResolvedScriptPack pack in runtimeUsablePacks)
        {
            var contents = loadedPacks[pack];

            var runtime = new LoadedScriptPackRuntime(
                pack,
                contents.Libraries,
                contents.Effects
            );

            result.Catalog.Add(runtime);
        }

        return result;
    }
}
