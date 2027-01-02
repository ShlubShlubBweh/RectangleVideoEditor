using System;

namespace RectangleVideoEditor.Rendering;

public static class SpritePixelTransformService
{
    /// <summary>
    /// Applies hitbox flips and rotation to an already rotated sprite pixel buffer.
    /// Flips are applied before clockwise rotation.
    /// </summary>
    public static byte[] Transform(
        byte[] sourcePixels,
        int width,
        int height,
        bool horizontalFlip,
        bool verticalFlip,
        int rotation,
        out int outputWidth,
        out int outputHeight)
    {
        ArgumentNullException.ThrowIfNull(sourcePixels);

        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(width), "Pixel dimensions must be positive.");

        if (sourcePixels.Length != checked(width * height * 4))
            throw new ArgumentException(
                "Pixel buffer length does not match its dimensions.",
                nameof(sourcePixels));

        if (rotation != 0 &&
            rotation != 90 &&
            rotation != 180 &&
            rotation != 270)
        {
            throw new InvalidOperationException(
                "Invalid hitbox rotation angle.");
        }

        outputWidth = rotation == 90 || rotation == 270
            ? height
            : width;

        outputHeight = rotation == 90 || rotation == 270
            ? width
            : height;

        byte[] outputPixels = new byte[
            checked(outputWidth * outputHeight * 4)];

        for (int sourceY = 0; sourceY < height; sourceY++)
        {
            for (int sourceX = 0; sourceX < width; sourceX++)
            {
                int flippedX = horizontalFlip
                    ? width - 1 - sourceX
                    : sourceX;

                int flippedY = verticalFlip
                    ? height - 1 - sourceY
                    : sourceY;

                int destinationX;
                int destinationY;

                switch (rotation)
                {
                    case 0:
                        destinationX = flippedX;
                        destinationY = flippedY;
                        break;

                    case 90:
                        destinationX = height - 1 - flippedY;
                        destinationY = flippedX;
                        break;

                    case 180:
                        destinationX = width - 1 - flippedX;
                        destinationY = height - 1 - flippedY;
                        break;

                    case 270:
                        destinationX = flippedY;
                        destinationY = width - 1 - flippedX;
                        break;

                    default:
                        throw new InvalidOperationException(
                            "Invalid hitbox rotation angle.");
                }

                int sourceIndex =
                    (sourceY * width + sourceX) * 4;

                int destinationIndex =
                    (destinationY * outputWidth + destinationX) * 4;

                Array.Copy(
                    sourcePixels,
                    sourceIndex,
                    outputPixels,
                    destinationIndex,
                    4);
            }
        }

        return outputPixels;
    }

    /// <summary>
    /// Crops an already transformed pixel buffer by removing pixels
    /// from its four edges.
    /// </summary>
    public static byte[] Crop(
        byte[] sourcePixels,
        int width,
        int height,
        int clipLeft,
        int clipTop,
        int clipRight,
        int clipBottom,
        out int outputWidth,
        out int outputHeight)
    {
        ArgumentNullException.ThrowIfNull(sourcePixels);

        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(width), "Pixel dimensions must be positive.");

        if (sourcePixels.Length != checked(width * height * 4))
            throw new ArgumentException(
                "Pixel buffer length does not match its dimensions.",
                nameof(sourcePixels));

        if (clipLeft < 0 || clipTop < 0 ||
            clipRight < 0 || clipBottom < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(clipLeft), "Clipping values cannot be negative.");
        }

        outputWidth = checked(width - clipLeft - clipRight);
        outputHeight = checked(height - clipTop - clipBottom);

        if (outputWidth <= 0 || outputHeight <= 0)
            throw new InvalidOperationException(
                "Clipping would remove the entire sprite.");

        byte[] outputPixels = new byte[
            checked(outputWidth * outputHeight * 4)];

        int sourceStride = checked(width * 4);
        int outputStride = checked(outputWidth * 4);

        for (int y = 0; y < outputHeight; y++)
        {
            int sourceIndex =
                (y + clipTop) * sourceStride + clipLeft * 4;

            int destinationIndex = y * outputStride;

            Array.Copy(
                sourcePixels,
                sourceIndex,
                outputPixels,
                destinationIndex,
                outputStride);
        }

        return outputPixels;
    }
}