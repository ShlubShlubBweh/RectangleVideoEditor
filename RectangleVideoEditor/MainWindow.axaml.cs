using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Services.Audio;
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

        if (!viewModel.PreviewTransform.IsFitEnabled)
            return;

        viewModel.PreviewTransform.FitToViewport(
            viewModel.Project.Width,
            viewModel.Project.Height,
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
    }

    // Called whenever the pointer hovers the video preview viewport,
    // and there's a mouse wheel input.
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

    // Called when clicking a track header.
    private void TrackHeader_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Border border)
            return;

        if (border.DataContext is not TimelineTrackViewModel trackViewModel)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Check whether Shift is currently held.
        bool extendSelection =
            (e.KeyModifiers & KeyModifiers.Shift) != 0;

        viewModel.SelectTrack(trackViewModel, extendSelection);
    }

    // Called when clicking Add beside an audio asset.
    private void AddAudioAssetToTimeline_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not Models.AudioAsset audioAsset)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddAudioClipToAppropriateTrack(audioAsset);
    }

    private void ApplyPaletteColor_Click(
    object? sender,
    RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.DataContext is not PaletteColorViewModel paletteColor)
        {
            return;
        }

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.ApplyPaletteColor(paletteColor);
    }

    // Called when clicking the button to refresh the video preview.
    private void RefreshPreview_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Generate a new preview frame.
        viewModel.RefreshPreview();

        // Render the new frame.
        _frameRenderer.Render(
            VideoCanvas,
            viewModel.PreviewFrame,
            viewModel.Project
        );

        Debug.WriteLine(
            $"Rendered canvas children: {VideoCanvas.Children.Count}"
        );

        Debug.WriteLine(
            $"Canvas dimensions: {VideoCanvas.Bounds.Width}x{VideoCanvas.Bounds.Height}"
        );

        Debug.WriteLine(
            $"Preview zoom: {viewModel.PreviewTransform.Zoom}, " +
            $"Offset: ({viewModel.PreviewTransform.OffsetX}, " +
            $"{viewModel.PreviewTransform.OffsetY})"
        );

        foreach (Control child in VideoCanvas.Children)
        {
            Debug.WriteLine(
                $"Visual element: Bounds={child.Bounds}, " +
                $"IsVisible={child.IsVisible}, Opacity={child.Opacity}"
            );
        }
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

    // Called when clicking Save Project in the File menu.
    private void SaveProject_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.SaveProject();
    }

    // Called when clicking Open Project in the File menu.
    private async void OpenProject_Click(
        object? sender,
        RoutedEventArgs e)
    {
        // Open a folder picker.
        IReadOnlyList<IStorageFolder> folders =
            await StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions
                {
                    Title = "Open Project",
                    AllowMultiple = false
                }
            );

        // Stop if the user cancelled the dialog.
        if (folders.Count == 0)
            return;

        // Get the selected folder's local filesystem path.
        string projectDirectory = folders[0].Path.LocalPath;

        // Load the selected project.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.LoadProject(projectDirectory);
    }

    // Called when clicking the audio import option from the menu.
    private async void ImportAudio_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        var selectedFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Import Audio",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("Audio files")
                {
                    Patterns = AudioImportSettings.SupportedExtensions
                        .Select(extension => $"*{extension}")
                        .ToArray()
                }
                }
            }
        );



        // Stop if the user cancelled the file picker.
        if (selectedFiles.Count == 0)
            return;

        // Get the selected file.
        using var selectedFile = selectedFiles[0];

        // Get its local filesystem path.
        string? sourceFilePath = selectedFile.TryGetLocalPath();

        if (sourceFilePath == null)
            return;

        // Get the current project.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the audio file into the project.
        viewModel.ImportAudio(sourceFilePath);
    }


    // Called when clicking the image import option from the menu.
    private async void ImportImage_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Ask the user to select an image file.
        var imageFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Import Image",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("PNG images")
                    {
                        Patterns = new[] { "*.png" }
                    }
                }
            }
        );

        // Stop if the user cancelled.
        if (imageFiles.Count == 0)
            return;

        string? imageFilePath = imageFiles[0].TryGetLocalPath();

        if (imageFilePath == null)
            return;

        // Get the current project ViewModel.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the image into the project.
        viewModel.ImportImage(imageFilePath);
    }


    private async void ImportAnimation_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Ask the user to select the animation atlas image.
        var imageFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Select Animation Atlas Image",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("PNG images")
                {
                    Patterns = new[] { "*.png" }
                }
                }
            }
        );

        // Stop if the user cancelled.
        if (imageFiles.Count == 0)
            return;

        string? imageFilePath = imageFiles[0].TryGetLocalPath();

        if (imageFilePath == null)
            return;

        // Ask the user to select the Aseprite JSON metadata.
        var metadataFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Select Animation Metadata",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("JSON files")
                {
                    Patterns = new[] { "*.json" }
                }
                }
            }
        );

        // Stop if the user cancelled.
        if (metadataFiles.Count == 0)
            return;

        string? metadataFilePath = metadataFiles[0].TryGetLocalPath();

        if (metadataFilePath == null)
            return;

        // Get the current project ViewModel.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the animation into the project.
        viewModel.ImportAnimation(imageFilePath, metadataFilePath);
    }

    // Called when clicking Add beside an available effect.
    private void AddEffectToTimeline_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not Models.LoadedEffectScript effect)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddEffectToTimeline(effect);
    }

    private void ClearEffectAssetSlot_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not EffectAssetSlotViewModel assetSlot)
            return;

        assetSlot.SelectedAsset = null;
    }

    private void EffectClip_PointerPressed(
    object? sender,
    PointerPressedEventArgs e)
    {
        if (sender is not Border border)
            return;

        if (border.DataContext is not TimelineEffectViewModel effect)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.SelectEffect(effect);
    }

    private void DeleteSelectedEffect_Click(
    object? sender,
    RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.DeleteSelectedEffect();
    }

    private void MainWindow_KeyDown(
    object? sender,
    KeyEventArgs e)
    {
        if (e.Key == Key.Delete &&
            e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (DataContext is not MainWindowViewModel viewModel)
                return;

            viewModel.DeleteSelectedEffect();

            e.Handled = true;
        }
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
