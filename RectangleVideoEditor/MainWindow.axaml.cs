using Avalonia.Controls;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Temporarily run the rendering test.
        var previewTestRunner = new PreviewTestRunner();
        var result = previewTestRunner.CreateTestFrame();

        // Render the processed frame.
        var frameRenderer = new FrameRenderer();
        frameRenderer.Render(
            VideoCanvas,
            result.Frame,
            result.Project
        );
    }
}