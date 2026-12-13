
using System.Collections.Generic;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents a Lua library script loaded from a ScriptPack.
/// </summary>
public class LoadedLibraryScript
{
    /// <summary>
    /// Path to the library file, relative to the pack's Libraries directory.
    /// </summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>
    /// Namespace segments used to expose this library in Lua.
    /// </summary>
    public List<string> NamespaceSegments { get; set; } = new();

    /// <summary>
    /// The Lua source code contained in the library file.
    /// </summary>
    public string SourceCode { get; set; } = string.Empty;
}
