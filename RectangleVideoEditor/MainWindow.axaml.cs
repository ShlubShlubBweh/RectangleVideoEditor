
using Avalonia.Controls;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.ViewModels;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    private readonly FrameRenderer _frameRenderer = new();

    public MainWindow()
    {
        InitializeComponent();

        // Create the ViewModel.
        var viewModel = new MainWindowViewModel();

        // Associate it with the window.
        DataContext = viewModel;

        // Render the preview.
        _frameRenderer.Render(
            VideoCanvas,
            viewModel.PreviewFrame,
            viewModel.Project
        );
    }
}
