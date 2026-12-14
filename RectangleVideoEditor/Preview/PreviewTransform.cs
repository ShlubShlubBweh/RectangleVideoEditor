
using System;
using System.ComponentModel;

namespace RectangleVideoEditor.Preview;

/// <summary>
/// Stores and calculates the visual transformation of the video preview.
/// </summary>
public sealed class PreviewTransform : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private double _zoom = 1.0;
    private double _offsetX;
    private double _offsetY;

    /// <summary>
    /// The current display magnification.
    /// 1.0 represents 100% zoom.
    /// </summary>
    public double Zoom => _zoom;

    /// <summary>
    /// The horizontal position of the canvas inside the viewport.
    /// </summary>
    public double OffsetX => _offsetX;

    /// <summary>
    /// The vertical position of the canvas inside the viewport.
    /// </summary>
    public double OffsetY => _offsetY;

    /// <summary>
    /// Whether the video canvas should be resized to fit the viewport,
    /// whenever the viewport gets resized.
    /// </summary>
    private bool _isFitEnabled = true;

    public bool IsFitEnabled => _isFitEnabled;

    /// <summary>
    /// Sets whether fit mode is active.
    /// </summary>
    /// <param name="enabled"></param>
    private void SetFitEnabled(bool enabled)
    {
        if (_isFitEnabled == enabled)
            return;

        _isFitEnabled = enabled;

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(IsFitEnabled))
        );
    }

    /// <summary>
    /// Fits the entire video inside the available viewport,
    /// preserving its aspect ratio and centering it.
    /// </summary>
    public void FitToViewport(
        double videoWidth,
        double videoHeight,
        double viewportWidth,
        double viewportHeight)
    {
        if (videoWidth <= 0 || videoHeight <= 0 ||
            viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        double horizontalScale = viewportWidth / videoWidth;
        double verticalScale = viewportHeight / videoHeight;

        _zoom = Math.Min(horizontalScale, verticalScale);

        _offsetX = (viewportWidth - videoWidth * _zoom) / 2.0;
        _offsetY = (viewportHeight - videoHeight * _zoom) / 2.0;

        // Ensures that fit mode is on
        SetFitEnabled(true);

        NotifyTransformationChanged();
    }

    /// <summary>
    /// Changes the zoom while keeping the specified viewport
    /// position anchored to the same video coordinates.
    /// </summary>
    public void ZoomAt(
        double cursorX,
        double cursorY,
        double newZoom)
    {
        if (newZoom <= 0 || !double.IsFinite(newZoom))
            return;

        double videoX = (cursorX - _offsetX) / _zoom;
        double videoY = (cursorY - _offsetY) / _zoom;

        _offsetX = cursorX - videoX * newZoom;
        _offsetY = cursorY - videoY * newZoom;

        _zoom = newZoom;

        // Ensures that fit mode is off
        SetFitEnabled(false);

        NotifyTransformationChanged();
    }

    private void NotifyTransformationChanged()
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(Zoom))
        );

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(OffsetX))
        );

        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(nameof(OffsetY))
        );
    }
}
