
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel
{
    public Project Project { get; }
    public ProcessedFrame PreviewFrame { get; }

    public MainWindowViewModel()
    {
        // Temporarily generate the test frame.
        var previewTestRunner = new PreviewTestRunner();
        var result = previewTestRunner.CreateTestFrame();

        Project = result.Project;
        PreviewFrame = result.Frame;
    }
}
