
using System;

namespace RectangleVideoEditor.Models;

/// <summary>
/// Represents an audio file imported into the project.
/// </summary>
public class AudioAsset
{
    /// <summary>
    /// Uniquely identifies this audio asset.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The display name of the audio asset.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The path to the audio file, relative to the project directory.
    /// </summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>
    /// The duration of the audio file.
    /// </summary>
    public TimeSpan Duration { get; set; }

    public string DisplayName
    {
        get
        {
            string extension = System.IO.Path.GetExtension(RelativePath)
                .TrimStart('.')
                .ToUpperInvariant();

            string duration = Duration.ToString(@"hh\:mm\:ss");

            return $"{Name} ({extension}) - {duration}";
        }
    }
}
