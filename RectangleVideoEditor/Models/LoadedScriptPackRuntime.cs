
using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a ScriptPack and its loaded runtime contents.
/// </summary>
public class LoadedScriptPackRuntime
{
    public ResolvedScriptPack Pack { get; }

    public LoadedScriptPackLibraries Libraries { get; }

    public LoadedScriptPackEffects EffectCatalog { get; }

    public LoadedScriptPackRuntime(
        ResolvedScriptPack pack,
        LoadedScriptPackLibraries libraries,
        LoadedScriptPackEffects effects)
    {
        Pack = pack ?? throw new ArgumentNullException(nameof(pack));
        Libraries = libraries ?? throw new ArgumentNullException(nameof(libraries));
        EffectCatalog = effects ?? throw new ArgumentNullException(nameof(effects));

        if (!ReferenceEquals(Libraries.Pack, Pack))
        {
            throw new ArgumentException(
                "The loaded libraries do not belong to the supplied ScriptPack."
            );
        }

        if (!ReferenceEquals(EffectCatalog.Pack, Pack))
        {
            throw new ArgumentException(
                "The loaded effects do not belong to the supplied ScriptPack."
            );
        }

        if (!Pack.IsValid || !Libraries.IsValid || !EffectCatalog.IsValid)
        {
            throw new ArgumentException(
                "Cannot create a runtime instance from an invalid ScriptPack."
            );
        }
    }
}
