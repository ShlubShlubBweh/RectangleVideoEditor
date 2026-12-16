
using System;
using System.IO;
using System.Linq;
using RectangleVideoEditor.Models;
using TagLibSharp2.Core;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Imports audio files into a project.
/// </summary>
public class AudioAssetImporter
{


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

        if (!AudioImportSettings.SupportedExtensions.Contains(
            fileExtension,
            StringComparer.OrdinalIgnoreCase))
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

        string assetName = Path.GetFileNameWithoutExtension(sourceFilePath);

        AudioAsset? existingAsset = project.AudioAssets.FirstOrDefault(
            asset =>
                string.Equals(
                    asset.Name,
                    assetName,
                    StringComparison.OrdinalIgnoreCase
                )
                &&
                string.Equals(
                    Path.GetExtension(asset.RelativePath),
                    fileExtension,
                    StringComparison.OrdinalIgnoreCase
                )
        );

        if (existingAsset != null)
        {
            return existingAsset;
        }

        var mediaResult = MediaFile.Read(sourceFilePath);

        if (!mediaResult.IsSuccess)
        {
            throw new InvalidDataException(
                $"Unable to read audio metadata: {mediaResult.Error}"
            );
        }

        if (mediaResult.File is not IMediaFile mediaFile)
        {
            throw new InvalidDataException(
                "The audio file does not expose readable audio properties."
            );
        }

        TimeSpan duration;

        using (mediaFile)
        {
            var audioProperties = mediaFile.AudioProperties;

            if (audioProperties == null)
            {
                throw new InvalidDataException(
                    "The audio file does not contain readable audio properties."
                );
            }

            duration = audioProperties.Duration;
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
            Name = assetName,
            RelativePath = $"{AudioImportSettings.AudioAssetsRelativeDirectory}/{fileName}",
            Duration = duration
        };

        project.AudioAssets.Add(asset);

        return asset;
    }
}
