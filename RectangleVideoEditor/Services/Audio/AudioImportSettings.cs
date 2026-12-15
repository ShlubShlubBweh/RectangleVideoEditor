
using System.Collections.Generic;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Contains settings related to audio importing.
/// </summary>
public static class AudioImportSettings
{
    public const string AudioAssetsRelativeDirectory = "Assets/Audio";

    public static IReadOnlyList<string> SupportedExtensions { get; } =
        new List<string>
        {
            ".wav",
            ".mp3",
            ".ogg"
        }.AsReadOnly();
}
