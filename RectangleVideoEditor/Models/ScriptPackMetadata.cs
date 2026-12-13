using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Describes a script pack and its dependencies.
/// </summary>
public class ScriptPackMetadata
{
    // Permanently identifies this pack, independently of its name or folder.
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    // Human-readable name of the pack.
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    // Semantic version of this pack.
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    // Dependencies required by this pack.
    // The dictionary key is the Lua namespace alias.
    [JsonPropertyName("dependencies")]
    public Dictionary<string, ScriptPackDependency> Dependencies { get; set; }
        = new();
}