
using System;
using System.Collections.Generic;
using System.IO;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Imports audio files into a project.
/// </summary>
public class AudioAssetImporter
{

    private static readonly HashSet<string> SupportedExtensions =
    new(StringComparer.OrdinalIgnoreCase)
    {
        ".wav",
        ".mp3",
        ".ogg"
    };

    /// <summary>
    /// Imports an audio file into the project.
    /// </summary>

    public AudioAsset ImportAudio(
        Project project,
        string sourceFilePath)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new ArgumentException(
                "Source file path cannot be empty.",
                nameof(sourceFilePath)
            );
        }

        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException(
                "The source audio file does not exist.",
                sourceFilePath
            );
        }

        string fileExtension = Path.GetExtension(sourceFilePath);

        if (!SupportedExtensions.Contains(fileExtension))
        {
            throw new NotSupportedException(
                $"Audio format '{fileExtension}' is not supported."
            );
        }

        if (project.Paths == null)
        {
            throw new InvalidOperationException(
                "The project has no initialized paths."
            );
        }

        if (project.AudioAssets == null)
        {
            throw new InvalidOperationException(
                "The project's audio asset collection cannot be null."
            );
        }

        string fileName = Guid.NewGuid() + fileExtension;

        string destinationPath = Path.Combine(
            project.Paths.AudioDirectory,
            fileName
        );

        Directory.CreateDirectory(project.Paths.AudioDirectory);

        File.Copy(sourceFilePath, destinationPath);

        var asset = new AudioAsset
        {
            Name = Path.GetFileNameWithoutExtension(sourceFilePath),
            RelativePath = $"Assets/Audio/{fileName}"
        };

        project.AudioAssets.Add(asset);

        return asset;
    }
}
