
using Avalonia.Controls;
using RectangleVideoEditor.Services;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Temporarily run the rendering test.
        var previewTestRunner = new PreviewTestRunner();
        previewTestRunner.RenderTestFrame(VideoCanvas);
    }
}
