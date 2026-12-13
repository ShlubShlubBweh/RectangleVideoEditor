
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a discovered script pack and any problems found while inspecting it.
/// </summary>
public class DiscoveredScriptPack
{
    public string DirectoryPath { get; }

    public ScriptPackMetadata? Metadata { get; set; }

    public List<string> Errors { get; } = new();

    public bool IsValid => Errors.Count == 0;

    public DiscoveredScriptPack(string directoryPath)
    {
        DirectoryPath = directoryPath;
    }
}
