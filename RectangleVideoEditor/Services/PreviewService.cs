
using System;
using System.Diagnostics;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Processing;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Temporarily runs the application's rendering test.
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
        // Validate the current project.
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

        // Generate a frame using the current project and its timeline.
        var timelineFrameGenerator = new TimelineFrameGenerator(
            runtimeCatalog
        );

        FrameData sourceFrame = timelineFrameGenerator.GenerateFrame(
            project,
            frameNumber
        );

        // Process the generated frame.
        return _processor.Process(
            sourceFrame,
            project
        );
    }
}
