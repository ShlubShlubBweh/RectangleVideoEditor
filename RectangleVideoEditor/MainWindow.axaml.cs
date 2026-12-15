
using System;
using Avalonia.Controls;
using Avalonia.Input;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.ViewModels;
using RectangleVideoEditor.Preview;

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

        if (!viewModel.PreviewTransform.IsFitEnabled)
            return;

        viewModel.PreviewTransform.FitToViewport(
            viewModel.Project.Width,
            viewModel.Project.Height,
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
    }

    private void PreviewViewport_PointerWheelChanged(
    object? sender,
    PointerWheelEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        double currentZoom = viewModel.PreviewTransform.Zoom;

        double zoomFactor = Math.Pow(
            PreviewSettings.ZoomFactorPerWheelStep,
            e.Delta.Y
        );

        double newZoom = currentZoom * zoomFactor;

        // Keep zoom within reasonable limits.
        newZoom = Math.Clamp(
            newZoom,
            PreviewSettings.MinimumZoom,
            PreviewSettings.MaximumZoom
        );

        // Get the cursor position relative to the preview viewport.
        var cursorPosition = e.GetPosition(PreviewViewport);

        viewModel.PreviewTransform.ZoomAt(
            cursorPosition.X,
            cursorPosition.Y,
            newZoom
        );

        e.Handled = true;
    }

    // Called when clicking the button to add a Video track.
    private void AddVideoTrack_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddVideoTrack();
    }

    // Called when clicking the button to add an Audio track.
    private void AddAudioTrack_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddAudioTrack();
    }

    // Called when clicking the button to set Fit mode to On.
    private void FitPreview_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.PreviewTransform.FitToViewport(
            viewModel.Project.Width,
            viewModel.Project.Height,
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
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
