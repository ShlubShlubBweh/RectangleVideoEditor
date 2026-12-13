using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Contains the result of loading installed ScriptPacks for runtime use.
/// </summary>
public class ScriptPackRuntimeLoadResult
{
    public ScriptPackRuntimeCatalog Catalog { get; } = new();

    public List<string> Errors { get; } = new();

    public bool IsValid => Errors.Count == 0;
}