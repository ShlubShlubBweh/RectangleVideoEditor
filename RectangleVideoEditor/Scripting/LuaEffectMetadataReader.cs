
using System;
using System.Collections.Generic;
using System.Globalization;
using NLua;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Scripting;

/// <summary>
/// Executes an effect script and retrieves its declared metadata.
/// ScriptPack libraries and declared dependencies are available
/// through the Lua library registrar.
/// </summary>
public class LuaEffectMetadataReader
{
    private const int SupportedApiVersion = 1;

    public EffectScriptMetadata ReadMetadata(
        string script,
        LoadedScriptPackLibraries currentPack,
        Func<ResolvedScriptPack, LoadedScriptPackLibraries?> getLibraries)
    {
        ArgumentNullException.ThrowIfNull(script);

        using var lua = new Lua();

        // Create the Skare namespace.
        lua.DoString("skare = {}");

        // Create a unique sentinel used to express explicit nil defaults.
        lua.DoString("skare.nilValue = {}");

        LuaTable skare = lua.GetTable("skare")
            ?? throw new InvalidOperationException(
                "The global 'skare' table could not be created."
            );

        LuaTable nilValue = (LuaTable)skare["nilValue"];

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

        return ReadMetadataTable(metadata, nilValue);
    }

    private static EffectScriptMetadata ReadMetadataTable(
        LuaTable metadata,
        LuaTable nilValue)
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

        ReadAssetSlots(metadata, result);
        ReadParameters(metadata, result, nilValue);
        ReadHitbox(metadata, result);

        return result;
    }


    private static void ReadHitbox(
        LuaTable metadata,
        EffectScriptMetadata result)
    {
        object? hitboxValue = metadata["hitbox"];

        // Hitbox configuration is optional.
        if (hitboxValue == null)
            return;

        if (hitboxValue is not LuaTable hitbox)
        {
            throw new InvalidOperationException(
                "Effect metadata field 'hitbox' must be a Lua table."
            );
        }

        var hitboxMetadata = new EffectHitboxMetadata();

        hitboxMetadata.OriginX =
            ReadOptionalDouble(hitbox, "originX", hitboxMetadata.OriginX);

        hitboxMetadata.OriginY =
            ReadOptionalDouble(hitbox, "originY", hitboxMetadata.OriginY);

        hitboxMetadata.BodyOffsetX =
            ReadOptionalInt(hitbox, "bodyOffsetX", hitboxMetadata.BodyOffsetX);

        hitboxMetadata.BodyOffsetY =
            ReadOptionalInt(hitbox, "bodyOffsetY", hitboxMetadata.BodyOffsetY);

        hitboxMetadata.BodyWidth =
            ReadOptionalInt(hitbox, "bodyWidth", hitboxMetadata.BodyWidth);

        hitboxMetadata.BodyHeight =
            ReadOptionalInt(hitbox, "bodyHeight", hitboxMetadata.BodyHeight);

        hitboxMetadata.HorizontalFlipEnabled =
            ReadOptionalBool(
                hitbox,
                "horizontalFlipEnabled",
                hitboxMetadata.HorizontalFlipEnabled
            );

        hitboxMetadata.HorizontalFlip =
            ReadOptionalBool(
                hitbox,
                "horizontalFlip",
                hitboxMetadata.HorizontalFlip
            );

        hitboxMetadata.VerticalFlipEnabled =
            ReadOptionalBool(
                hitbox,
                "verticalFlipEnabled",
                hitboxMetadata.VerticalFlipEnabled
            );

        hitboxMetadata.VerticalFlip =
            ReadOptionalBool(
                hitbox,
                "verticalFlip",
                hitboxMetadata.VerticalFlip
            );

        hitboxMetadata.RotationEnabled =
            ReadOptionalBool(hitbox, "rotationEnabled", hitboxMetadata.RotationEnabled);

        double rotationValue = ReadOptionalDouble(
            hitbox,
            "rotation",
            0.0
        );

        int quarterTurns = (int)(
            ((Math.Floor(rotationValue) % 4) + 4) % 4
        );

        hitboxMetadata.Rotation = quarterTurns * 90;

        hitboxMetadata.ClippingEnabled =
            ReadOptionalBool(hitbox, "clippingEnabled", hitboxMetadata.ClippingEnabled);

        hitboxMetadata.ClipToBody =
            ReadOptionalBool(hitbox, "clipToBody", hitboxMetadata.ClipToBody);

        object? sizingModeValue = hitbox["bodySizingMode"];

        if (sizingModeValue != null)
        {
            if (sizingModeValue is not string sizingMode)
            {
                throw new InvalidOperationException(
                    "Hitbox field 'bodySizingMode' must be a string."
                );
            }

            hitboxMetadata.BodySizingMode = hitbox["bodySizingMode"] switch
            {
                null => hitboxMetadata.BodySizingMode,

                "fixed" => EffectHitboxBodySizingMode.Fixed,
                "resizable" => EffectHitboxBodySizingMode.Resizable,
                "automatic" => EffectHitboxBodySizingMode.Automatic,

                string unknownSizingMode => throw new InvalidOperationException(
                    $"Unknown hitbox body sizing mode '{unknownSizingMode}'."
                ),

                _ => throw new InvalidOperationException(
                    "Hitbox field 'bodySizingMode' must be a string."
                )
            };
        }

        if (hitboxMetadata.BodyWidth < 0 ||
            hitboxMetadata.BodyHeight < 0)
        {
            throw new InvalidOperationException(
                "Hitbox body dimensions cannot be negative."
            );
        }

        if (hitboxMetadata.Rotation < 0 ||
            hitboxMetadata.Rotation > 270 ||
            hitboxMetadata.Rotation % 90 != 0)
        {
            throw new InvalidOperationException(
                "Hitbox rotation must be 0, 90, 180 or 270 degrees."
            );
        }

        if (hitboxMetadata.HorizontalFlip &&
            !hitboxMetadata.HorizontalFlipEnabled)
        {
            throw new InvalidOperationException(
                "An initial horizontal hitbox flip requires 'horizontalFlipEnabled = true'."
            );
        }

        if (hitboxMetadata.VerticalFlip &&
            !hitboxMetadata.VerticalFlipEnabled)
        {
            throw new InvalidOperationException(
                "An initial vertical hitbox flip requires 'verticalFlipEnabled = true'."
            );
        }

        if (hitboxMetadata.Rotation != 0 &&
            !hitboxMetadata.RotationEnabled)
        {
            throw new InvalidOperationException(
                "A non-zero initial hitbox rotation requires 'rotationEnabled = true'."
            );
        }

        if (hitboxMetadata.ClipToBody &&
            !hitboxMetadata.ClippingEnabled)
        {
            throw new InvalidOperationException(
                "Initial hitbox clipping requires 'clippingEnabled = true'."
            );
        }

        result.Hitbox = hitboxMetadata;
    }

    private static double ReadOptionalDouble(
        LuaTable table,
        string fieldName,
        double defaultValue)
    {
        object? value = table[fieldName];

        if (value == null)
            return defaultValue;

        if (!IsNumeric(value))
        {
            throw new InvalidOperationException(
                $"Hitbox field '{fieldName}' must be numeric."
            );
        }

        double number = Convert.ToDouble(
            value,
            CultureInfo.InvariantCulture
        );

        if (!double.IsFinite(number))
        {
            throw new InvalidOperationException(
                $"Hitbox field '{fieldName}' must be finite."
            );
        }

        return number;
    }

    private static int ReadOptionalInt(
        LuaTable table,
        string fieldName,
        int defaultValue)
    {
        object? value = table[fieldName];

        if (value == null)
            return defaultValue;

        if (!IsNumeric(value))
        {
            throw new InvalidOperationException(
                $"Hitbox field '{fieldName}' must be an integer."
            );
        }

        double number = Convert.ToDouble(
            value,
            CultureInfo.InvariantCulture
        );

        if (!double.IsFinite(number) ||
            number != Math.Truncate(number) ||
            number < int.MinValue ||
            number > int.MaxValue)
        {
            throw new InvalidOperationException(
                $"Hitbox field '{fieldName}' must be a valid integer."
            );
        }

        return (int)number;
    }

    private static bool ReadOptionalBool(
        LuaTable table,
        string fieldName,
        bool defaultValue)
    {
        object? value = table[fieldName];

        if (value == null)
            return defaultValue;

        if (value is not bool boolean)
        {
            throw new InvalidOperationException(
                $"Hitbox field '{fieldName}' must be a boolean."
            );
        }

        return boolean;
    }


    private static void ReadAssetSlots(
        LuaTable metadata,
        EffectScriptMetadata result)
    {
        object? assetSlotsValue = metadata["assetSlots"];

        if (assetSlotsValue == null)
            return;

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

    private static void ReadParameters(
        LuaTable metadata,
        EffectScriptMetadata result,
        LuaTable nilValue)
    {
        object? parametersValue = metadata["parameters"];

        if (parametersValue == null)
            return;

        if (parametersValue is not LuaTable parameters)
        {
            throw new InvalidOperationException(
                "Effect metadata field 'parameters' must be a Lua table."
            );
        }

        foreach (object key in parameters.Keys)
        {
            if (key is not string parameterName ||
                !LuaIdentifierValidator.IsValid(parameterName))
            {
                throw new InvalidOperationException(
                    "Every parameter must have a valid Lua identifier as its name."
                );
            }

            if (parameters[parameterName] is not LuaTable parameter)
            {
                throw new InvalidOperationException(
                    $"Parameter '{parameterName}' must be a Lua table."
                );
            }

            result.Parameters.Add(
                parameterName,
                ReadParameter(parameter, parameterName, nilValue)
            );
        }
    }

    private static EffectParameterMetadata ReadParameter(
        LuaTable parameter,
        string parameterName,
        LuaTable nilValue)
    {
        object? displayNameValue = parameter["displayName"];

        if (displayNameValue is not string displayName ||
            string.IsNullOrWhiteSpace(displayName))
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' must have a non-empty string 'displayName'."
            );
        }

        string description = "No description.";

        if (HasKey(parameter, "description"))
        {
            object? descriptionValue = parameter["description"];

            if (descriptionValue is not string suppliedDescription)
            {
                throw new InvalidOperationException(
                    $"Parameter '{parameterName}' must have a string 'description' when specified."
                );
            }

            description = suppliedDescription;
        }

        object? typeValue = parameter["type"];

        if (typeValue is not string typeName)
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' must have a string 'type'."
            );
        }

        EffectParameterType type = typeName switch
        {
            "initial" => EffectParameterType.Initial,
            "event" => EffectParameterType.Event,
            "gradual" => EffectParameterType.Gradual,

            _ => throw new InvalidOperationException(
                $"Parameter '{parameterName}' has unknown type '{typeName}'."
            )
        };

        object? fieldsValue = parameter["fields"];

        if (fieldsValue is not LuaTable fields)
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' must have a 'fields' table."
            );
        }

        var result = new EffectParameterMetadata
        {
            DisplayName = displayName,
            Description = description,
            Type = type
        };

        int gradualFieldCount = 0;

        foreach (object key in fields.Keys)
        {
            if (key is not string fieldName ||
                !LuaIdentifierValidator.IsValid(fieldName))
            {
                throw new InvalidOperationException(
                    $"Every field of parameter '{parameterName}' " +
                    "must have a valid Lua identifier as its name."
                );
            }

            if (fields[fieldName] is not LuaTable field)
            {
                throw new InvalidOperationException(
                    $"Field '{fieldName}' of parameter '{parameterName}' " +
                    "must be a Lua table."
                );
            }

            bool hasGradual = HasKey(field, "gradual");
            bool isGradual = false;

            if (hasGradual)
            {
                if (type != EffectParameterType.Gradual)
                {
                    throw new InvalidOperationException(
                        $"Field '{fieldName}' of parameter '{parameterName}' " +
                        "cannot declare 'gradual' because the parameter is not gradual."
                    );
                }

                if (field["gradual"] is not bool gradualValue)
                {
                    throw new InvalidOperationException(
                        $"Field '{fieldName}' of parameter '{parameterName}' " +
                        "must have a boolean 'gradual' value."
                    );
                }

                isGradual = gradualValue;
            }

            if (isGradual)
                gradualFieldCount++;

            // HasDefault tells whether the script supplied a default, skare.nilValue
            // being a supplied default while Lua nil isn't.
            // Checking for DefaultValue == null doesn't differentiate Lua nil from Lua
            // skare.nilValue, hence this hasDefault variable.
            //
            // Use case : C# uses a default 0 value for Gradual parameters with a missing "default"
            // default field (Lua nil). Meanwhile, setting a Gradual default to skare.nilValue
            // would be considered invalid.
            bool hasDefault = HasKey(field, "default");
            object? defaultValue = null;

            if (hasDefault)
            {
                object? luaDefault = field["default"];

                if (ReferenceEquals(luaDefault, nilValue))
                {
                    defaultValue = null;
                }
                else
                {
                    defaultValue = ConvertLuaValue(
                        luaDefault,
                        nilValue,
                        new HashSet<LuaTable>(
                            ReferenceEqualityComparer.Instance
                        )
                    );
                }
            }
            else if (type == EffectParameterType.Gradual && isGradual)
            {
                // An omitted default on the gradual field means zero.
                defaultValue = 0.0;
            }

            if (type == EffectParameterType.Gradual && isGradual)
            {
                if (defaultValue is not null && !IsNumeric(defaultValue))
                {
                    throw new InvalidOperationException(
                        $"The gradual field '{fieldName}' of parameter " +
                        $"'{parameterName}' must have a numeric default."
                    );
                }

                if (hasDefault && defaultValue == null)
                {
                    throw new InvalidOperationException(
                        $"The gradual field '{fieldName}' of parameter " +
                        $"'{parameterName}' cannot have an explicit nil default."
                    );
                }
            }

            result.Fields.Add(
                fieldName,
                new EffectParameterFieldMetadata
                {
                    HasDefault = hasDefault,
                    DefaultValue = defaultValue,
                    IsGradual = isGradual
                }
            );
        }

        if (result.Fields.Count == 0)
        {
            throw new InvalidOperationException(
                $"Parameter '{parameterName}' must declare at least one field."
            );
        }

        if (type == EffectParameterType.Gradual &&
            gradualFieldCount != 1)
        {
            throw new InvalidOperationException(
                $"Gradual parameter '{parameterName}' must declare " +
                "exactly one field with 'gradual = true'."
            );
        }

        return result;
    }

    /// <summary>
    /// Converts Lua values into managed values so they remain usable
    /// after the metadata reader's Lua environment is disposed.
    /// Lua tables become dictionaries with their original keys.
    /// </summary>
    private static object? ConvertLuaValue(
        object? value,
        LuaTable nilValue,
        HashSet<LuaTable> tablesBeingConverted)
    {
        if (value == null || ReferenceEquals(value, nilValue))
            return null;

        if (value is LuaTable table)
        {
            if (!tablesBeingConverted.Add(table))
            {
                throw new InvalidOperationException(
                    "Circular Lua tables cannot be used as parameter defaults."
                );
            }

            try
            {
                var converted = new Dictionary<object, object?>();

                foreach (object key in table.Keys)
                {
                    if (key is LuaTable)
                    {
                        throw new InvalidOperationException(
                            "Lua tables used as parameter defaults cannot " +
                            "have table keys."
                        );
                    }

                    if (key is not string && !IsNumeric(key) && key is not bool)
                    {
                        throw new InvalidOperationException(
                            "A parameter default table contains an unsupported key type."
                        );
                    }

                    converted.Add(
                        key,
                        ConvertLuaValue(
                            table[key],
                            nilValue,
                            tablesBeingConverted
                        )
                    );
                }

                return converted;
            }
            finally
            {
                tablesBeingConverted.Remove(table);
            }
        }

        if (value is string or bool || IsNumeric(value))
            return value;

        throw new InvalidOperationException(
            $"Unsupported Lua value type '{value.GetType().Name}' " +
            "in a parameter default."
        );
    }

    private static bool HasKey(LuaTable table, string key)
    {
        foreach (object existingKey in table.Keys)
        {
            if (existingKey is string existingName &&
                existingName == key)
            {
                return true;
            }
        }

        return false;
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
