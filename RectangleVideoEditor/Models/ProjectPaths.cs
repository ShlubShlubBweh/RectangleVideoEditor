
using System;
using System.IO;

namespace RectangleVideoEditor.Models;

public class ProjectPaths
{
    public string ProjectDirectory { get; }

    public string AssetsDirectory =>
        Path.Combine(ProjectDirectory, "Assets");

    public string SpritesDirectory =>
        Path.Combine(AssetsDirectory, "Sprites");

    public string AudioDirectory =>
        Path.Combine(AssetsDirectory, "Audio");

    public string ScriptpacksDirectory =>
        Path.Combine(ProjectDirectory, "Scriptpacks");

    public string ExportsDirectory =>
        Path.Combine(ProjectDirectory, "Exports");

    public string ProjectFilePath =>
        Path.Combine(ProjectDirectory, "project.json");

    public ProjectPaths(string projectDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);

        ProjectDirectory = Path.GetFullPath(projectDirectory);
    }

    public void CreateDirectories()
    {
        Directory.CreateDirectory(SpritesDirectory);
        Directory.CreateDirectory(AudioDirectory);
        Directory.CreateDirectory(ScriptpacksDirectory);
        Directory.CreateDirectory(ExportsDirectory);
    }
}
