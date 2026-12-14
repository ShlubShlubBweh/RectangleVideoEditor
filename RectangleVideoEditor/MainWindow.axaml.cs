
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.ViewModels;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    private readonly FrameRenderer _frameRenderer = new();

    // Called whenever the preview viewport size changes.
    private void PreviewViewport_SizeChanged(
    object? sender,
    SizeChangedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        if (!viewModel.PreviewFitEnabled)
            return;

        viewModel.SetPreviewZoomToFit(
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
    }

    // 
    private void ZoomSlider_ValueChanged(
    object? sender,
    RangeBaseValueChangedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.PreviewZoom = e.NewValue;
    }

    public MainWindow()
    {
        InitializeComponent();

        // Create the ViewModel.
        var viewModel = new MainWindowViewModel();

        // Associate it with the window.
        DataContext = viewModel;

        // Render the preview.
        // Done here rather than in a ViewModel, since
        // the renderer interacts with Avalonia.
        _frameRenderer.Render(
            VideoCanvas,
            viewModel.PreviewFrame,
            viewModel.Project
        );
    }
}
