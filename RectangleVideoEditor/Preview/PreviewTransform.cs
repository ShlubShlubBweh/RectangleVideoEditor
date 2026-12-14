
using System;

namespace RectangleVideoEditor.Preview;

/// <summary>
/// Stores and calculates the visual transformation of the video preview.
/// </summary>
public sealed class PreviewTransform
{
    /// <summary>
    /// The current display magnification.
    /// 1.0 represents 100% zoom.
    /// </summary>
    public double Zoom { get; private set; } = 1.0;

    /// <summary>
    /// The horizontal position of the canvas inside the viewport.
    /// </summary>
    public double OffsetX { get; private set; }

    /// <summary>
    /// The vertical position of the canvas inside the viewport.
    /// </summary>
    public double OffsetY { get; private set; }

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

        Zoom = Math.Min(horizontalScale, verticalScale);

        OffsetX = (viewportWidth - videoWidth * Zoom) / 2.0;
        OffsetY = (viewportHeight - videoHeight * Zoom) / 2.0;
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

        // Find the video coordinates underneath the cursor.
        double videoX = (cursorX - OffsetX) / Zoom;
        double videoY = (cursorY - OffsetY) / Zoom;

        // Calculate the new canvas position.
        OffsetX = cursorX - videoX * newZoom;
        OffsetY = cursorY - videoY * newZoom;

        Zoom = newZoom;
    }
}
