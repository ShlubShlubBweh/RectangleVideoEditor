
using System;
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Stores the runtime instances of installed ScriptPacks.
/// </summary>
public class ScriptPackRuntimeCatalog
{
    private readonly Dictionary<(Guid PackId, string Version), LoadedScriptPackRuntime>
        _packs = new();

    public IEnumerable<LoadedScriptPackRuntime> Packs => _packs.Values;

    public int Count => _packs.Count;

    /// <summary>
    /// Adds a loaded ScriptPack to the catalogue.
    /// </summary>
    public void Add(LoadedScriptPackRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);

        var metadata = runtime.Pack.Metadata
            ?? throw new InvalidOperationException(
                "The ScriptPack has no metadata."
            );

        var key = (metadata.Id, metadata.Version);

        if (!_packs.TryAdd(key, runtime))
        {
            throw new InvalidOperationException(
                $"ScriptPack '{metadata.Id}' version '{metadata.Version}' " +
                "is already present in the runtime catalogue."
            );
        }
    }

    /// <summary>
    /// Attempts to find a ScriptPack using its ID and exact version.
    /// </summary>
    public bool TryGetPack(
        Guid packId,
        string version,
        out LoadedScriptPackRuntime? runtime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        return _packs.TryGetValue(
            (packId, version),
            out runtime
        );
    }
}
