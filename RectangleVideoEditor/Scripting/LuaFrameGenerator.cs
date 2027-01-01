// Lua scripts can provide decimal values for numeric fields that are converted to integers.
// The LuaFrameGenerator rounds these values using MidpointRounding.AwayFromZero.
// Rectangle colorIndex fields must still contain an exact integer palette index.

using System;
using System.Globalization;
using System.Collections.Generic;
using System.Text.Json;
using NLua;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor.Scripting;

public class LuaFrameGenerator
{
    // This value should be at the location meant for centralizing skare
    // constraint, not hardcoded here.
    private const int MaximumColorIndex = 3;

    /// <summary>
    /// Generates a FrameData object from a Lua script and the current lifetime of this script's event.
    /// </summary>
    /// <param name="script">A Lua script defining skare.draw() and returning drawing instructions.</param>
    /// <param name="elapsedSeconds">The current lifetime of the Lua script's event</param>
    /// <returns></returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public FrameData GenerateFrame(
        string script,
        double elapsedSeconds,
        LoadedScriptPackLibraries currentPackLibraries,
        ScriptPackRuntimeCatalog runtimeCatalog,
        IReadOnlyDictionary<string, EvaluatedEffectParameter>? parameters,
        IReadOnlyDictionary<string, SpriteAsset>? assets,
        EffectDrawContext context)
    {

        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(currentPackLibraries);
        ArgumentNullException.ThrowIfNull(runtimeCatalog);
        ArgumentNullException.ThrowIfNull(context);

        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

        using var lua = new Lua();

        // Create the Skare namespace.
        lua.DoString("skare = {}");

        LuaTable luaSkare = lua.GetTable("skare")
            ?? throw new InvalidOperationException(
                "Could not initialize the Skare namespace."
            );

        // Create a unique value representing JSON null.
        lua.NewTable("__skareJsonNull");

        LuaTable luaJsonNull = lua.GetTable("__skareJsonNull");

        luaSkare["jsonNull"] = luaJsonNull;

        // Create the metatable used to identify JSON arrays.
        lua.NewTable("__skareJsonArrayMetatable");

        LuaTable luaJsonArrayMetatable =
            lua.GetTable("__skareJsonArrayMetatable");

        luaJsonArrayMetatable["__jsonArray"] = true;

        luaSkare["__jsonArrayMetatable"] = luaJsonArrayMetatable;

        // Register the lazy-loading library system.
        var libraryRegistrar = new LuaLibraryRegistrar(
            lua,
            currentPackLibraries,
            runtimeCatalog
        );

        // Create a Lua table containing the script parameters.
        lua.NewTable("__timelineParameters");

        LuaTable luaParameters = lua.GetTable("__timelineParameters");

        // Create a Lua table containing the assets assigned to this effect.
        lua.NewTable("__timelineAssets");

        LuaTable luaAssets = lua.GetTable("__timelineAssets");

        if (assets != null)
        {
            int assetIndex = 0;

            foreach (var asset in assets)
            {
                if (string.IsNullOrWhiteSpace(asset.Key))
                {
                    throw new ArgumentException(
                        "Asset slot names cannot be empty or whitespace."
                    );
                }

                ArgumentNullException.ThrowIfNull(asset.Value);

                string tableName = $"__timelineAsset{assetIndex}";
                lua.NewTable(tableName);

                LuaTable luaAsset = lua.GetTable(tableName);

                // The image ID is an opaque handle that Lua can pass back
                // to the C# drawing system.
                luaAsset["image"] = asset.Value.Id.ToString("D");
                luaAsset["width"] = asset.Value.PixelWidth;
                luaAsset["height"] = asset.Value.PixelHeight;

                luaAssets[asset.Key] = luaAsset;

                // Animation assets also expose their complete JSON metadata.
                if (asset.Value is AnimationAsset animationAsset)
                {
                    using JsonDocument document =
                        JsonDocument.Parse(animationAsset.MetadataJson);

                    luaAsset["metadata"] = ConvertJsonToLua(
                        lua,
                        document.RootElement,
                        luaJsonNull,
                        luaJsonArrayMetatable,
                        isMetadataRoot: true
                    );
                }

                assetIndex++;
            }
        }

        if (parameters != null)
        {
            foreach (var parameter in parameters)
            {
                if (string.IsNullOrWhiteSpace(parameter.Key))
                {
                    throw new ArgumentException(
                        "Parameter names cannot be empty or whitespace."
                    );
                }

                EvaluatedEffectParameter evaluated = parameter.Value
                    ?? throw new ArgumentException(
                        $"Parameter '{parameter.Key}' cannot be null."
                    );

                LuaTable luaParameter = CreateLuaTable(lua);

                // Add the evaluated state.
                luaParameter["state"] = ConvertObjectToLua(
                    lua,
                    evaluated.State
                );

                // Add the time since the most recent keyframe, when available.
                if (evaluated.TimeSinceKeyframeSeconds.HasValue)
                {
                    luaParameter["timeSinceKeyframe"] =
                        evaluated.TimeSinceKeyframeSeconds.Value;
                }

                // Add the complete keyframe sequence.
                LuaTable luaKeyFrames = CreateLuaTable(lua);

                for (int i = 0; i < evaluated.KeyFrames.Count; i++)
                {
                    EffectParameterKeyFrame keyFrame =
                        evaluated.KeyFrames[i];

                    LuaTable luaKeyFrame = CreateLuaTable(lua);

                    luaKeyFrame["frame"] = keyFrame.Frame;

                    luaKeyFrame["state"] = ConvertObjectToLua(
                        lua,
                        keyFrame.State
                    );

                    luaKeyFrame["interpolation"] =
                        GetInterpolationName(keyFrame.Interpolation);

                    // Lua arrays use indices starting at 1.
                    luaKeyFrames[i + 1] = luaKeyFrame;
                }

                luaParameter["keyFrames"] = luaKeyFrames;

                luaParameters[parameter.Key] = luaParameter;
            }
        }

        // Create a Lua table containing project and timeline information.
        LuaTable luaContext = CreateLuaTable(lua);

        luaContext["fps"] = context.Fps;
        luaContext["canvasWidth"] = context.CanvasWidth;
        luaContext["canvasHeight"] = context.CanvasHeight;
        luaContext["currentFrame"] = context.CurrentFrame;
        luaContext["effectFrame"] = context.EffectFrame;

        // Create a Lua table containing the project's rectangle palette.
        LuaTable luaColors = CreateLuaTable(lua);

        for (int i = 0; i < context.Colors.Count; i++)
        {
            ProjectColor color = context.Colors[i];

            // Create a separate Lua table for this color.
            LuaTable luaColor = CreateLuaTable(lua);

            luaColor["red"] = (int)color.Red;
            luaColor["green"] = (int)color.Green;
            luaColor["blue"] = (int)color.Blue;

            // Lua arrays use one-based indexing.
            luaColors[i + 1] = luaColor;
        }

        luaContext["colors"] = luaColors;

        // Create a Lua table containing the current hitbox configuration.
        LuaTable luaHitbox = CreateLuaTable(lua);

        luaHitbox["originX"] = context.Hitbox.OriginX;
        luaHitbox["originY"] = context.Hitbox.OriginY;

        luaHitbox["bodySizingMode"] =
            context.Hitbox.BodySizingMode.ToString().ToLowerInvariant();

        luaHitbox["bodyOffsetX"] = context.Hitbox.BodyOffsetX;
        luaHitbox["bodyOffsetY"] = context.Hitbox.BodyOffsetY;

        // Automatic sizing does not have evaluated dimensions available yet.
        if (context.Hitbox.BodySizingMode !=
            EffectHitboxBodySizingMode.Automatic)
        {
            luaHitbox["bodyWidth"] = context.Hitbox.BodyWidth;
            luaHitbox["bodyHeight"] = context.Hitbox.BodyHeight;
        }

        luaHitbox["horizontalFlip"] = context.Hitbox.HorizontalFlip;
        luaHitbox["verticalFlip"] = context.Hitbox.VerticalFlip;
        luaHitbox["rotation"] = context.Hitbox.Rotation;
        luaHitbox["clipToBody"] = context.Hitbox.ClipToBody;

        luaContext["hitbox"] = luaHitbox;

        // Execute the Lua script.
        lua.DoString(script);

        // Retrieve the Skare draw function.
        var drawFunction = luaSkare["draw"] as LuaFunction;

        if (drawFunction == null)
        {
            throw new InvalidOperationException(
                "Lua script must define a skare.draw(elapsedSeconds, parameters, assets, context) function."
            );
        }

        // Execute draw() and retrieve its returned table.
        object[] results = drawFunction.Call(
            elapsedSeconds,
            luaParameters,
            luaAssets,
            luaContext
        );

        if (results.Length != 1 || results[0] is not LuaTable drawingInstructions)
        {
            throw new InvalidOperationException(
                "The skare.draw() function must return exactly one table containing drawing instructions."
            );
        }

        var frame = new FrameData();

        // Check that the returned table is a sequential array.
        int count = 0;
        int maximumIndex = 0;

        foreach (object key in drawingInstructions.Keys)
        {
            // (me) Isn't there a simpler way to check that the value is not numeric?
            if (key is string || key is bool || key is not IConvertible)
                throw new InvalidOperationException(
                    "The drawing-instruction table must use sequential numeric indices."
                );

            double index = Convert.ToDouble(key, CultureInfo.InvariantCulture);

            if (!double.IsFinite(index) ||
                index < 1 ||
                index != Math.Truncate(index) ||
                index > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "The drawing-instruction table contains an invalid index."
                );
            }

            count++;
            maximumIndex = Math.Max(maximumIndex, (int)index);
        }

        if (count != maximumIndex)
        {
            throw new InvalidOperationException(
                "The drawing-instruction table must not contain missing indices."
            );
        }


        // Convert each Lua drawing instruction into a C# drawing command.
        for (int i = 1; i <= maximumIndex; i++)
        {
            if (drawingInstructions[i] is not LuaTable instruction)
            {
                throw new InvalidOperationException(
                    $"Drawing instruction {i} must be a Lua table."
                );
            }

            // Identify the drawing instruction type.
            // Missing skareType is temporarily accepted for backward compatibility.
            object? skareTypeValue = instruction["skareType"];

            if (skareTypeValue != null && skareTypeValue is not string)
            {
                throw new InvalidOperationException(
                    $"Drawing instruction {i}: field 'skareType' must be a string."
                );
            }

            string? skareType = skareTypeValue as string;

            // Rectangle drawing.
            if (skareType == null || skareType == SkareDrawingTypes.Rectangle)
            {
                frame.Commands.Add(new RectangleData
                {
                    X = ReadRoundedInteger(instruction, "x", i),
                    Y = ReadRoundedInteger(instruction, "y", i),
                    Width = ReadPositiveInteger(instruction, "width", i),
                    Height = ReadPositiveInteger(instruction, "height", i),
                    ColorIndex = ReadColorIndex(instruction, i)
                });
            }
            // Sprite drawing.
            else if (skareType == SkareDrawingTypes.Sprite)
            {
                frame.Commands.Add(new SpriteData
                {
                    AssetId = ReadGuid(instruction, "source", i),

                    X = ReadRoundedInteger(instruction, "x", i),
                    Y = ReadRoundedInteger(instruction, "y", i),

                    SourceX = ReadRoundedInteger(instruction, "sourceX", i),
                    SourceY = ReadRoundedInteger(instruction, "sourceY", i),

                    Width = ReadPositiveInteger(instruction, "width", i),
                    Height = ReadPositiveInteger(instruction, "height", i),

                    Rotation = ReadRotation(instruction, i),

                    OriginX = ReadOptionalNumber(instruction, "originX", i),
                    OriginY = ReadOptionalNumber(instruction, "originY", i)
                });
            }
            else
            {
                throw new InvalidOperationException(
                    $"Drawing instruction {i}: unsupported drawing type '{skareType}'."
                );
            }
        }

        return frame;
    }

    /// <summary>
    /// Converts a JSON value into its equivalent Lua representation.
    /// </summary>
    private static object ConvertJsonToLua(
        Lua lua,
        JsonElement json,
        LuaTable jsonNull,
        LuaTable jsonArrayMetatable,
        bool isMetadataRoot = false,
        bool zeroBasedArray = false)
    {
        switch (json.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    LuaTable luaObject = (LuaTable)lua.DoString("return {}")[0];

                    foreach (JsonProperty property in json.EnumerateObject())
                    {
                        luaObject[property.Name] = ConvertJsonToLua(
                            lua,
                            property.Value,
                            jsonNull,
                            jsonArrayMetatable,
                            zeroBasedArray:
                                isMetadataRoot && property.Name == "frames"
                        );
                    }

                    return luaObject;
                }

            case JsonValueKind.Array:
                {
                    LuaTable luaArray = (LuaTable)lua.DoString("return {}")[0];

                    int index = zeroBasedArray ? 0 : 1;

                    foreach (JsonElement element in json.EnumerateArray())
                    {
                        luaArray[index] = ConvertJsonToLua(
                            lua,
                            element,
                            jsonNull,
                            jsonArrayMetatable
                        );

                        index++;
                    }

                    // Mark this table as an array.
                    LuaFunction setMetatable = lua.GetFunction("setmetatable")
                        ?? throw new InvalidOperationException(
                            "Could not access Lua's setmetatable function."
                        );

                    setMetatable.Call(luaArray, jsonArrayMetatable);

                    return luaArray;
                }

            case JsonValueKind.String:
                return json.GetString()!;

            case JsonValueKind.Number:
                return json.GetDouble();

            case JsonValueKind.True:
                return true;

            case JsonValueKind.False:
                return false;

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return jsonNull;

            default:
                throw new InvalidOperationException(
                    $"Unsupported JSON value kind: {json.ValueKind}."
                );
        }
    }

    private static int ReadRoundedInteger(
        LuaTable table,
        string field,
        int instructionIndex)
    {
        double number = ReadNumber(table, field, instructionIndex);

        double rounded = Math.Round(
            number,
            MidpointRounding.AwayFromZero
        );

        if (rounded < int.MinValue || rounded > int.MaxValue)
        {
            throw new InvalidOperationException(
                $"Drawing instruction {instructionIndex}: field '{field}' " +
                "is outside the valid integer range."
            );
        }

        return (int)rounded;
    }

    private static int ReadPositiveInteger(
        LuaTable table,
        string field,
        int instructionIndex)
    {
        int value = ReadRoundedInteger(table, field, instructionIndex);

        if (value <= 0)
        {
            throw new InvalidOperationException(
                $"Drawing instruction {instructionIndex}: field '{field}' must be numeric."
            );
        }

        return value;
    }

    // Color indexes should be zero-based in C# internals, and
    // one-based wherever the user deals with them (Lua scripts,
    // display names, etc.)
    private static int ReadColorIndex(
        LuaTable table,
        int rectangleIndex)
    {
        double number = ReadNumber(table, "colorIndex", rectangleIndex);

        if (number != Math.Truncate(number) ||
            number < 1 ||
            number > MaximumColorIndex + 1)
        {
            throw new InvalidOperationException(
                $"Rectangle {rectangleIndex}: field 'colorIndex' " +
                $"must be an integer between 1 and {MaximumColorIndex + 1}."
            );
        }

        // Convert Lua's one-based index to C#'s zero-based index.
        return (int)number - 1;
    }


    private static Guid ReadGuid(
        LuaTable table,
        string field,
        int instructionIndex)
    {
        object? value = table[field];

        if (value is not string guidString ||
            !Guid.TryParse(guidString, out Guid assetId) ||
            assetId == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"Drawing instruction {instructionIndex}: " +
                $"field '{field}' must contain a valid asset ID."
            );
        }

        return assetId;
    }

    private static double ReadOptionalNumber(
    LuaTable table,
    string field,
    int instructionIndex)
    {
        // An omitted origin offset defaults to zero.
        if (table[field] == null)
            return 0;

        return ReadNumber(table, field, instructionIndex);
    }

    // Read the Rotation argument for drawing sprites in Lua scripts.
    // Lua can use any numeric and finite number.
    // The determined value is then converted in degrees like so :
    // degrees = [ ((Math.Floor(number) % 4) + 4) % 4 ] * 90
    private static int ReadRotation(
        LuaTable table,
        int instructionIndex)
    {
        // Rotation is optional. If omitted, use 0 degrees.
        if (table["rotation"] == null)
            return 0;

        double number = ReadNumber(
            table,
            "rotation",
            instructionIndex
        );

        // Round down, then wrap around to the range 0–3.
        // Done this way to handle negatives
        int quarterTurns = (int)(
            ((Math.Floor(number) % 4) + 4) % 4
        );

        // Convert quarter-turns into degrees.
        return quarterTurns * 90;
    }

    private static double ReadNumber(
        LuaTable table,
        string field,
        int instructionIndex)
    {
        object? value = table[field];

        // Only accept actual numeric types.
        // Strings and booleans are deliberately excluded.
        if (value is not (
            byte or sbyte or
            short or ushort or
            int or uint or
            long or ulong or
            float or double or decimal))
        {
            throw new InvalidOperationException(
                $"Rectangle {instructionIndex}: field '{field}' must be numeric."
            );
        }

        double number = Convert.ToDouble(
            value,
            CultureInfo.InvariantCulture
        );

        if (!double.IsFinite(number))
        {
            throw new InvalidOperationException(
                $"Drawing instruction {instructionIndex}: field '{field}' " +
                "must be a finite number."
            );
        }

        return number;
    }

    /// <summary>
    /// Creates an empty Lua table.
    /// </summary>
    private static LuaTable CreateLuaTable(Lua lua)
    {
        return (LuaTable)lua.DoString("return {}")[0];
    }

    /// <summary>
    /// Converts a managed parameter value into its Lua equivalent.
    /// </summary>
    private static object? ConvertObjectToLua(
        Lua lua,
        object? value)
    {
        if (value == null)
        {
            // NLua converts this to Lua nil.
            return null;
        }

        if (value is System.Collections.IDictionary dictionary)
        {
            LuaTable luaTable = CreateLuaTable(lua);

            foreach (System.Collections.DictionaryEntry entry in dictionary)
            {
                luaTable[entry.Key] = ConvertObjectToLua(
                    lua,
                    entry.Value
                );
            }

            return luaTable;
        }

        if (
            value is string
            or bool
            or byte
            or sbyte
            or short
            or ushort
            or int
            or uint
            or long
            or ulong
            or float
            or double
            or decimal
        )
        {
            return value;
        }

        throw new InvalidOperationException(
            $"Unsupported parameter value type '{value.GetType().Name}'."
        );
    }

    /// <summary>
    /// Converts an interpolation mode into its Lua-facing name.
    /// </summary>
    private static string GetInterpolationName(
        EffectInterpolationMode interpolation)
    {
        return interpolation switch
        {
            EffectInterpolationMode.Hold => "hold",
            EffectInterpolationMode.Linear => "linear",
            EffectInterpolationMode.EaseIn => "easeIn",
            EffectInterpolationMode.EaseOut => "easeOut",
            EffectInterpolationMode.EaseInOut => "easeInOut",

            _ => throw new ArgumentOutOfRangeException(
                nameof(interpolation),
                interpolation,
                "Unsupported interpolation mode."
            )
        };
    }
}