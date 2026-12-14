
using System;
using System.ComponentModel;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Preview;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public Project Project { get; }
    public ProcessedFrame PreviewFrame { get; }

    /// <summary>
    /// Controls the visual transformation of the video preview.
    /// </summary>
    public PreviewTransform PreviewTransform { get; } = new();

    /// <summary>
    /// The display scale of the video preview.
    /// </summary>
    private double _previewZoom = 1.0;
    public double PreviewZoom
    {
        get => _previewZoom;
        set
        {
            if (_previewZoom == value)
                return;

            _previewZoom = value;

            // Disable fitting mode ; the video canvas scale won't
            // change anymore upon resizing the preview viewport.
            PreviewFitEnabled = false;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(PreviewZoom))
            );
        }
    }

    // Indicates whether automatic fit is enabled.
    // If true, any resize of the preview viewport will cause a resize of the
    // video canvas, getting it to fit the size of the viewport.
    private bool _previewFitEnabled = true;
    public bool PreviewFitEnabled
    {
        get => _previewFitEnabled;
        set
        {
            if (_previewFitEnabled == value)
                return;

            _previewFitEnabled = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(PreviewFitEnabled))
            );
        }
    }

    // Zooms the video canvas so it fits the preview viewport.
    public void SetPreviewZoomToFit(
    double availableWidth,
    double availableHeight)
    {
        if (availableWidth <= 0 || availableHeight <= 0)
            return;

        double horizontalScale =
            availableWidth / Project.Width;

        double verticalScale =
            availableHeight / Project.Height;

        // Sets _previewZoom directly instead of doing it through PreviewZoom.
        // This is because changing PreviewZoom disables the previewFit mode,
        // which we don't want here.
        _previewZoom = Math.Min(
            horizontalScale,
            verticalScale
        );

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(PreviewZoom))
        );
    }

    public MainWindowViewModel()
    {
        // Temporarily generate the test frame.
        var previewTestRunner = new PreviewTestRunner();
        var result = previewTestRunner.CreateTestFrame();

        Project = result.Project;
        PreviewFrame = result.Frame;
    }
}
