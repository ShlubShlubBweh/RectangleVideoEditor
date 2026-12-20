
using System;
using System.Globalization;
using NLua;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Scripting;

/// <summary>
/// Executes an effect script and retrieves its declared metadata.
/// Because effect scripts cannot be required by other scripts,
/// we don't need to check an effect script dependencies when
/// retrieving its metadata.
/// 
/// A script that returns nil remains compatible, but a script
/// that returns a metadata table must explicitly declare apiVersion.
/// </summary>
public class LuaEffectMetadataReader
{
    private const int SupportedApiVersion = 1;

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

        if (results.Length != 1 || results[0] is not LuaTable metadata)
        {
            throw new InvalidOperationException(
                "An effect script must return exactly one metadata table."
            );
        }

        return ReadMetadataTable(metadata);
    }

    public EffectScriptMetadata ReadMetadata(
        string script,
        LoadedScriptPackLibraries currentPack,
        Func<ResolvedScriptPack, LoadedScriptPackLibraries?> getLibraries)
    {
        ArgumentNullException.ThrowIfNull(script);

        using var lua = new Lua();

        // Create the Skare namespace.
        lua.DoString("skare = {}");

        // Register the ScriptPack library system.
        _ = new LuaLibraryRegistrar(
            lua,
            currentPack,
            getLibraries
        );

        // Execute the effect script and retrieve its return value.
        object[] results = lua.DoString(script);

        // Older scripts may not return metadata.
        if (results.Length == 0 || results[0] == null)
        {
            return new EffectScriptMetadata();
        }

        if (results.Length != 1 || results[0] is not LuaTable metadata)
        {
            throw new InvalidOperationException(
                "An effect script must return exactly one metadata table."
            );
        }

        return ReadMetadataTable(metadata);
    }

    private static EffectScriptMetadata ReadMetadataTable(
        LuaTable metadata)
    {
        object? apiVersionValue = metadata["apiVersion"];

        if (!IsNumeric(apiVersionValue))
        {
            throw new InvalidOperationException(
                "Effect metadata must contain a numeric 'apiVersion'."
            );
        }

        double apiVersion = Convert.ToDouble(
            apiVersionValue,
            CultureInfo.InvariantCulture
        );

        if (!double.IsFinite(apiVersion) ||
            apiVersion != Math.Truncate(apiVersion) ||
            apiVersion != SupportedApiVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported effect API version '{apiVersionValue}'. " +
                $"Supported version: {SupportedApiVersion}."
            );
        }

        var result = new EffectScriptMetadata
        {
            ApiVersion = SupportedApiVersion
        };

        object? assetSlotsValue = metadata["assetSlots"];

        if (assetSlotsValue == null)
        {
            return result;
        }

        if (assetSlotsValue is not LuaTable assetSlots)
        {
            throw new InvalidOperationException(
                "Effect metadata field 'assetSlots' must be a Lua table."
            );
        }

        foreach (object key in assetSlots.Keys)
        {
            if (key is not string slotName ||
                !LuaIdentifierValidator.IsValid(slotName))
            {
                throw new InvalidOperationException(
                    "Every asset slot must have a valid Lua identifier as its name."
                );
            }

            if (assetSlots[slotName] is not LuaTable slot)
            {
                throw new InvalidOperationException(
                    $"Asset slot '{slotName}' must be a Lua table."
                );
            }

            result.AssetSlots.Add(
                slotName,
                ReadAssetSlot(slot, slotName)
            );
        }

        return result;
    }

    private static EffectAssetSlotMetadata ReadAssetSlot(
        LuaTable slot,
        string slotName)
    {
        object? displayNameValue = slot["displayName"];

        if (displayNameValue is not string displayName ||
            string.IsNullOrWhiteSpace(displayName))
        {
            throw new InvalidOperationException(
                $"Asset slot '{slotName}' must have a non-empty string 'displayName'."
            );
        }

        object? assetTypeValue = slot["assetType"];

        if (assetTypeValue is not string assetType ||
            (assetType != "image" && assetType != "animation"))
        {
            throw new InvalidOperationException(
                $"Asset slot '{slotName}' must have an 'assetType' of " +
                "'image' or 'animation'."
            );
        }

        object? requiredValue = slot["required"];

        if (requiredValue is not bool required)
        {
            throw new InvalidOperationException(
                $"Asset slot '{slotName}' must have a boolean 'required' value."
            );
        }

        return new EffectAssetSlotMetadata
        {
            DisplayName = displayName,
            AssetType = assetType,
            Required = required
        };
    }

    private static bool IsNumeric(object? value)
    {
        return value is
            byte or sbyte or
            short or ushort or
            int or uint or
            long or ulong or
            float or double or decimal;
    }
}
