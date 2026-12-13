
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents all effect scripts loaded from a ScriptPack.
/// </summary>
public class LoadedScriptPackEffects
{
    public ResolvedScriptPack Pack { get; }

    public List<LoadedEffectScript> Effects { get; } = new();

    public List<string> Errors { get; } = new();

    public bool IsValid => Pack.IsValid && Errors.Count == 0;

    public LoadedScriptPackEffects(ResolvedScriptPack pack)
    {
        Pack = pack;
    }
}
