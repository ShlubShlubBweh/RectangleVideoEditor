
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Contains the result of loading the Lua libraries of a resolved ScriptPack.
/// </summary>
public class LoadedScriptPackLibraries
{
    /// <summary>
    /// The resolved ScriptPack to which these libraries belong.
    /// </summary>
    public ResolvedScriptPack Pack { get; }

    /// <summary>
    /// The library scripts successfully loaded from the pack.
    /// </summary>
    public List<LoadedLibraryScript> Libraries { get; } = new();

    /// <summary>
    /// Errors encountered while loading the pack's libraries.
    /// </summary>
    public List<string> Errors { get; } = new();

    /// <summary>
    /// Indicates whether the pack and all its libraries are valid.
    /// </summary>
    public bool IsValid => Pack.IsValid && Errors.Count == 0;

    public LoadedScriptPackLibraries(ResolvedScriptPack pack)
    {
        Pack = pack;
    }
}
