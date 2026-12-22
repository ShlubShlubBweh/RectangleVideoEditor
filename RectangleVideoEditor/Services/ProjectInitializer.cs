using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

public class ProjectInitializer
{
    public Project CreateProject(string projectDirectory)
    {
        var paths = new ProjectPaths(projectDirectory);

        paths.CreateDirectories();

        return new Project
        {
            Paths = paths
        };
    }
}