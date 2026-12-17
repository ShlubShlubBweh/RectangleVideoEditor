using System;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents an effect script loaded from a ScriptPack.
/// </summary>
public class LoadedEffectScript
{
    /// <summary>
    /// The ScriptPack containing this effect.
    /// </summary>
    public ResolvedScriptPack Pack { get; }

    /// <summary>
    /// Relative path inside the ScriptPack's Effects directory.
    /// Uses forward slashes.
    /// </summary>
    public string RelativePath { get; }

    /// <summary>
    /// Lua source code of the effect.
    /// </summary>
    public string SourceCode { get; }

    /// <summary>
    /// Metadata declared by the effect script.
    /// </summary>
    public EffectScriptMetadata Metadata { get; }

    public LoadedEffectScript(
        ResolvedScriptPack pack,
        string relativePath,
        string sourceCode,
        EffectScriptMetadata metadata)
    {
        Pack = pack ?? throw new ArgumentNullException(nameof(pack));
        RelativePath = relativePath ?? throw new ArgumentNullException(nameof(relativePath));
        SourceCode = sourceCode ?? throw new ArgumentNullException(nameof(sourceCode));
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
    }
}