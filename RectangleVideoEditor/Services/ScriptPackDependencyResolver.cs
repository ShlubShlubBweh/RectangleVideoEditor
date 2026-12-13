
using System;
using System.Collections.Generic;
using System.Linq;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;
using Semver;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Resolves dependencies between discovered script packs.
/// </summary>
public class ScriptPackDependencyResolver
{
    public ScriptPackResolutionResult Resolve(
        ScriptPackDiscoveryResult discovery)
    {
        ArgumentNullException.ThrowIfNull(discovery);

        var result = new ScriptPackResolutionResult();

        result.Errors.AddRange(discovery.Errors);

        // Create a resolution entry for every discovered pack.
        foreach (var discoveredPack in discovery.Packs)
        {
            result.Packs.Add(
                new ResolvedScriptPack(discoveredPack)
            );
        }

        // Only packs that passed discovery are eligible to be selected
        // as dependencies.
        var candidates = result.Packs
            .Where(pack =>
                pack.IsValid &&
                pack.Metadata is not null)
            .ToList();

        // Resolve each pack's direct dependencies.
        foreach (var pack in candidates)
        {
            ResolvePackDependencies(pack, candidates);
        }

        // Detect circular dependencies in the resolved graph.
        DetectCircularDependencies(candidates);

        // A pack cannot be used if one of its dependencies is unusable.
        PropagateDependencyFailures(result.Packs);

        return result;
    }

    private static void ResolvePackDependencies(
        ResolvedScriptPack pack,
        List<ResolvedScriptPack> candidates)
    {
        if (pack.Metadata is null)
            return;

        foreach (var entry in pack.Metadata.Dependencies)
        {
            string alias = entry.Key;
            ScriptPackDependency dependency = entry.Value;

            if (!DependencyVersionRangeParser.TryParse(
                dependency.Version,
                out var versionRange))
            {
                pack.Errors.Add(
                    $"Dependency '{alias}' has an invalid version range: " +
                    $"'{dependency.Version}'."
                );

                continue;
            }

            ResolvedScriptPack? selectedPack =
                FindHighestCompatiblePack(
                    dependency.Id,
                    versionRange!,
                    candidates
                );

            if (selectedPack is null)
            {
                string dependencyName =
                    string.IsNullOrWhiteSpace(dependency.DisplayName)
                        ? dependency.Id.ToString()
                        : dependency.DisplayName;

                pack.Errors.Add(
                    $"Could not find an installed version of dependency " +
                    $"'{dependencyName}' ({dependency.Id}) satisfying " +
                    $"the version range '{dependency.Version}'."
                );

                continue;
            }

            pack.ResolvedDependencies.Add(alias, selectedPack);
        }
    }

    private static ResolvedScriptPack? FindHighestCompatiblePack(
        Guid requiredPackId,
        SemVersionRange versionRange,
        List<ResolvedScriptPack> candidates)
    {
        ResolvedScriptPack? bestPack = null;
        SemVersion? bestVersion = null;

        foreach (var candidate in candidates)
        {
            if (candidate.Metadata is null)
                continue;

            if (candidate.Metadata.Id != requiredPackId)
                continue;

            if (!SemanticVersionUtility.TryParse(
                candidate.Metadata.Version,
                out var candidateVersion))
            {
                continue;
            }

            if (candidateVersion is null ||
                !versionRange.Contains(candidateVersion))
            {
                continue;
            }

            if (bestVersion is null ||
                SemanticVersionUtility.ComparePrecedence(
                    candidateVersion,
                    bestVersion) > 0)
            {
                bestPack = candidate;
                bestVersion = candidateVersion;
            }
        }

        return bestPack;
    }

    private static void DetectCircularDependencies(
        List<ResolvedScriptPack> packs)
    {
        // 0 = not visited
        // 1 = currently being visited
        // 2 = completely visited
        var states = new Dictionary<ResolvedScriptPack, int>();

        var currentPath = new List<ResolvedScriptPack>();

        foreach (var pack in packs)
        {
            if (!states.ContainsKey(pack))
            {
                Visit(pack);
            }
        }

        void Visit(ResolvedScriptPack pack)
        {
            states[pack] = 1;
            currentPath.Add(pack);

            foreach (var dependency in pack.ResolvedDependencies.Values)
            {
                if (!states.TryGetValue(dependency, out int state))
                {
                    Visit(dependency);
                }
                else if (state == 1)
                {
                    // We found a dependency that is already on the
                    // current traversal path. This means there is a cycle.

                    int cycleStart = currentPath.IndexOf(dependency);

                    for (int i = cycleStart; i < currentPath.Count; i++)
                    {
                        ResolvedScriptPack cyclePack = currentPath[i];

                        cyclePack.Errors.Add(
                            "This pack is part of a circular dependency."
                        );
                    }
                }
            }

            currentPath.RemoveAt(currentPath.Count - 1);
            states[pack] = 2;
        }
    }

    private static void PropagateDependencyFailures(
        List<ResolvedScriptPack> packs)
    {
        bool changed;

        do
        {
            changed = false;

            foreach (var pack in packs)
            {
                // A pack already marked invalid needs no additional
                // dependency failure to establish that it is unusable.
                if (!pack.IsValid)
                    continue;

                foreach (var dependency in pack.ResolvedDependencies)
                {
                    if (!dependency.Value.IsValid)
                    {
                        pack.Errors.Add(
                            $"Dependency '{dependency.Key}' is unusable " +
                            "because it has one or more errors."
                        );

                        changed = true;
                        break;
                    }
                }
            }
        }
        while (changed);
    }
}
