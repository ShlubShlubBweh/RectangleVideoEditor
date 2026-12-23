
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RectangleVideoEditor.Serialization;

/// <summary>
/// Converts JSON values into ordinary C# values when deserializing
/// properties declared as object.
/// </summary>
public sealed class JsonObjectValueConverter : JsonConverter<object>
{
    public override object? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        using JsonDocument document = JsonDocument.ParseValue(ref reader);

        return ConvertJsonElement(document.RootElement);
    }

    public override void Write(
        Utf8JsonWriter writer,
        object value,
        JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(
            writer,
            value,
            value.GetType(),
            options);
    }

    private static object? ConvertJsonElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                return null;

            case JsonValueKind.True:
                return true;

            case JsonValueKind.False:
                return false;

            case JsonValueKind.String:
                return element.GetString();

            case JsonValueKind.Number:
                if (element.TryGetInt64(out long integer))
                    return integer;

                return element.GetDouble();

            case JsonValueKind.Object:
                var dictionary = new Dictionary<string, object?>();

                foreach (JsonProperty property in element.EnumerateObject())
                {
                    dictionary[property.Name] =
                        ConvertJsonElement(property.Value);
                }

                return dictionary;

            case JsonValueKind.Array:
                var list = new List<object?>();

                foreach (JsonElement item in element.EnumerateArray())
                {
                    list.Add(ConvertJsonElement(item));
                }

                return list;

            default:
                throw new JsonException(
                    $"Unsupported JSON value kind: {element.ValueKind}");
        }
    }
}
