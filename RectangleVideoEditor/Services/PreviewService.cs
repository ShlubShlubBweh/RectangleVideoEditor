
using System;
using System.Diagnostics;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Generates and processes preview frames for a project.
/// </summary>
public sealed class PreviewService
{
    private readonly ProjectValidator _validator = new();
    private readonly FrameProcessor _processor = new();

    public ProcessedFrame GeneratePreviewFrame(
        Project project,
        ScriptPackRuntimeCatalog runtimeCatalog,
        int frameNumber = 6)
    {

        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(runtimeCatalog);

        ValidateProject(project);

        // Generate a frame using the current project and its timeline.
        var timelineFrameGenerator = new TimelineFrameGenerator(
            runtimeCatalog
        );

        FrameData sourceFrame = timelineFrameGenerator.GenerateFrame(
            project,
            frameNumber
        );

        // Process the generated frame.
        ProcessedFrame processedFrame = _processor.Process(
            sourceFrame,
            project
        );

        if (processedFrame.Commands.Count > 0 &&
            processedFrame.Commands[0] is RectangleData rectangle)
        {
            Debug.WriteLine(
                $"Rectangle: X={rectangle.X}, Y={rectangle.Y}, " +
                $"Width={rectangle.Width}, Height={rectangle.Height}, " +
                $"ColorIndex={rectangle.ColorIndex}"
            );

            Debug.WriteLine(
                $"Palette color: {project.Palette.PaletteColors[rectangle.ColorIndex]}"
            );

            Debug.WriteLine(
                $"Project dimensions: {project.Width}x{project.Height}"
            );
        }

        Debug.WriteLine(
            $"Processed drawing commands: {processedFrame.Commands.Count}"
        );

        return processedFrame;
    }

    private void ValidateProject(Project project)
    {
        var errors = _validator.Validate(project);

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Debug.WriteLine(error);
            }

            throw new InvalidOperationException(
                "The project contains validation errors."
            );
        }
    }
}
