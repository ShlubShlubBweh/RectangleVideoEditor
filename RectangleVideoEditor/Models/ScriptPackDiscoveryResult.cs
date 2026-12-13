using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Contains all script packs discovered during a scan.
/// </summary>
public class ScriptPackDiscoveryResult
{
    public List<DiscoveredScriptPack> Packs { get; } = new();

    // Problems that prevented the scan itself from completing.
    public List<string> Errors { get; } = new();
}