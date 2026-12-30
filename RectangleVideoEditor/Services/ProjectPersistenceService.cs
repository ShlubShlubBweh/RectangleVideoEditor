using System;
using System.IO;
using System.Text.Json;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Serialization;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Saves and loads project data.
/// </summary>
public sealed class ProjectPersistenceService
{
    public void SaveProject(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);

        ProjectPaths paths = project.Paths
            ?? throw new InvalidOperationException(
                "The project has not been initialized.");

        JsonSerializerOptions options = CreateJsonSerializerOptions();

        string json = JsonSerializer.Serialize(project, options);

        File.WriteAllText(paths.ProjectFilePath, json);
    }

    public Project LoadProject(string projectDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);

        var paths = new ProjectPaths(projectDirectory);

        if (!File.Exists(paths.ProjectFilePath))
        {
            throw new FileNotFoundException(
                "The project file could not be found.",
                paths.ProjectFilePath);
        }

        string json = File.ReadAllText(paths.ProjectFilePath);

        Project? project = JsonSerializer.Deserialize<Project>(
            json,
            CreateJsonSerializerOptions());

        if (project is null)
        {
            throw new InvalidOperationException(
                "The project file does not contain valid project data.");
        }

        MigrateTimelineMarkers(project);

        project.Paths = paths;

        return project;
    }

    private static JsonSerializerOptions CreateJsonSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        options.Converters.Add(new JsonObjectValueConverter());

        return options;
    }

    // Ensures older projects retain their existing marker drawing order.
    private static void MigrateTimelineMarkers(Project project)
    {
        foreach (TimelineMarker marker in project.TimelineMarkers)
        {
            if (marker.LegacyCreationOrder.HasValue)
            {
                marker.MarkerNumber = marker.LegacyCreationOrder.Value + 1;
                marker.LegacyCreationOrder = null;
            }
        }
    }
}