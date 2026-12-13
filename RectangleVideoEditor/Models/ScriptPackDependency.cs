using System;
using System.Text.Json.Serialization;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Describes a dependency of a script pack on another script pack.
/// This data gets stored in the dependant script pack's metadata.
/// </summary>
public class ScriptPackDependency
{
    // Identifies the required pack.
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    // Semantic version range accepted by this dependency.
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    // Optional human-readable name used in diagnostics.
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }
}