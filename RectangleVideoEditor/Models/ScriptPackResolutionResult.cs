
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Contains the results of resolving all discovered script packs.
/// </summary>
public class ScriptPackResolutionResult
{
    public List<ResolvedScriptPack> Packs { get; } = new();

    // Errors that prevented or affected the overall resolution operation.
    public List<string> Errors { get; } = new();
}
