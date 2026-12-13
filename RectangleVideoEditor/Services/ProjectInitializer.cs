using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

public class ProjectInitializer
{
    public ProjectPaths Initialize(string projectDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);

        var paths = new ProjectPaths(projectDirectory);

        paths.CreateDirectories();

        return paths;
    }
}