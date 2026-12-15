
using System;
using System.Linq;
using System.IO;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Resolves project-relative audio asset paths.
/// This is because the playback system needs the actual filesystem path.
/// </summary>
public class AudioAssetPathResolver
{

    public string ResolvePath(Project project, AudioAsset asset)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(asset);

        if (project.Paths == null)
        {
            throw new InvalidOperationException(
                "The project has no initialized paths."
            );
        }

        if (string.IsNullOrWhiteSpace(asset.RelativePath))
        {
            throw new ArgumentException(
                "The audio asset has no relative path.",
                nameof(asset)
            );
        }

        string normalizedPath = asset.RelativePath.Replace('\\', '/');

        if (!normalizedPath.StartsWith(
                AudioImportSettings.AudioAssetsRelativeDirectory + "/",
                StringComparison.OrdinalIgnoreCase) ||
            normalizedPath.Split('/').Contains(".."))
        {
            throw new InvalidOperationException(
                "The audio asset has an invalid relative path."
            );
        }

        string fullPath = Path.GetFullPath(
            Path.Combine(
                project.Paths.ProjectDirectory,
                normalizedPath.Replace('/', Path.DirectorySeparatorChar)
            )
        );

        string audioDirectory = Path.GetFullPath(
            project.Paths.AudioDirectory
        );

        string audioDirectoryPrefix =
            audioDirectory.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            ) + Path.DirectorySeparatorChar;

        // Made to be compatible with Windows case-insensitive path comparisons,
        // and case-sensitive comparison for Linux/macOS.
        StringComparison pathComparison =
            Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        if (!fullPath.StartsWith(
                audioDirectoryPrefix,
                pathComparison))
        {
            throw new InvalidOperationException(
                "The audio asset path escapes the audio directory."
            );
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "The audio asset file could not be found.",
                fullPath
            );
        }

        return fullPath;
    }

}
