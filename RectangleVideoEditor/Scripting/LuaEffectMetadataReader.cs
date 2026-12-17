
using System;
using NLua;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Scripting;

/// <summary>
/// Executes an effect script and retrieves its declared metadata.
/// Because effect scripts cannot be required by other scripts,
/// we don't need to check an effect script dependencies when
/// retrieving its metadata.
/// 
/// a script that returns nil remains compatible, but a script
/// that returns a metadata table must explicitly declare apiVersion.
/// </summary>
public class LuaEffectMetadataReader
{
    public EffectScriptMetadata ReadMetadata(string script)
    {
        ArgumentNullException.ThrowIfNull(script);

        using var lua = new Lua();

        // Create the Skare namespace.
        lua.DoString("skare = {}");

        // Execute the effect script and retrieve its return value.
        object[] results = lua.DoString(script);

        // Older scripts may not return metadata.
        if (results.Length == 0 || results[0] == null)
        {
            return new EffectScriptMetadata();
        }

        if (results.Length != 1 || results[0] is not LuaTable)
        {
            throw new InvalidOperationException(
                "An effect script must return exactly one metadata table."
            );
        }

        // Metadata field validation will be implemented next.
        return new EffectScriptMetadata();
    }
}
