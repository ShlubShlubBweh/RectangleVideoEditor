
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a discovered script pack after dependency resolution.
/// </summary>
public class ResolvedScriptPack
{
    public DiscoveredScriptPack DiscoveredPack { get; }

    // Maps each dependency alias to the selected installed pack.
    public Dictionary<string, ResolvedScriptPack> ResolvedDependencies
    { get; } = new();

    public List<string> Errors { get; } = new();

    public bool IsValid => Errors.Count == 0;

    public ScriptPackMetadata? Metadata => DiscoveredPack.Metadata;

    public ResolvedScriptPack(DiscoveredScriptPack discoveredPack)
    {
        DiscoveredPack = discoveredPack;

        // Preserve errors found during the discovery stage.
        Errors.AddRange(discoveredPack.Errors);
    }
}
