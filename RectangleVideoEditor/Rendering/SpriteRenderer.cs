using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Validation;

namespace RectangleVideoEditor.Rendering;

public class SpriteRenderer
{
    private readonly Dictionary<Guid, CachedImage> _imageCache = new();

    private const int MaximumCachedCropsPerImage = 256;

    private sealed class CachedImage
    {
        public required byte[] PngData { get; init; }

        public required int Width { get; init; }

        public required int Height { get; init; }

        public required byte[] Pixels { get; init; }

        public Dictionary<CropCacheKey, byte[]> CropCache { get; } = new();
        
        public Queue<CropCacheKey> CropCacheOrder { get; } = new();
    }

    private readonly record struct CropCacheKey(
        int SourceX,
        int SourceY,
        int Width,
        int Height,
        byte AlphaThreshold
    );

    /// <summary>
    /// Creates a bitmap for a sprite, applying its alpha threshold
    /// and extracting its selected source region.
    /// </summary>
    public WriteableBitmap CreateBitmap(
        SpriteData sprite,
        SpriteAsset asset)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(asset);

        // Validate the rotation angle.
        // Hardcoded looks aight here, feels less janky than
        // centralizing "rotation1, rotation2, rotation3, rotation4".
        if (sprite.Rotation != 0 &&
            sprite.Rotation != 90 &&
            sprite.Rotation != 180 &&
            sprite.Rotation != 270)
        {
            throw new InvalidOperationException(
                "Invalid sprite rotation angle."
            );
        }

        // Validate sprite dimensions.
        if (sprite.Width < ProjectValidator.MinimumSpriteWidth ||
            sprite.Width > ProjectValidator.MaximumSpriteWidth ||
            sprite.Height < ProjectValidator.MinimumSpriteHeight ||
            sprite.Height > ProjectValidator.MaximumSpriteHeight)
        {
            throw new InvalidOperationException("Invalid sprite dimensions.");
        }

        // Validate the source image data.
        if (asset.PngData == null || asset.PngData.Length == 0)
        {
            throw new InvalidOperationException("Sprite asset contains no image data.");
        }

        if (asset.PixelWidth <= 0 || asset.PixelHeight <= 0)
        {
            throw new InvalidOperationException("Invalid sprite asset dimensions.");
        }

        // Validate the selected source region.
        if (sprite.SourceX < 0 ||
            sprite.SourceY < 0 ||
            sprite.SourceX + sprite.Width > asset.PixelWidth ||
            sprite.SourceY + sprite.Height > asset.PixelHeight)
        {
            throw new InvalidOperationException(
                "Sprite source region is outside the asset boundaries."
            );
        }

        // Get the cropped sprite pixels, using the cache when possible.
        byte[] spritePixels = GetCroppedPixels(asset, sprite);

        // Calculate the dimensions of the sprite after its own rotation.
        int rotatedWidth = sprite.Rotation == 90 || sprite.Rotation == 270
            ? sprite.Height
            : sprite.Width;

        int rotatedHeight = sprite.Rotation == 90 || sprite.Rotation == 270
            ? sprite.Width
            : sprite.Height;

        // Apply the sprite's own rotation first.
        byte[] rotatedPixels = RotatePixels(
            spritePixels,
            sprite.Width,
            sprite.Height,
            sprite.Rotation
        );

        // Apply hitbox flips and rotation afterwards.
        byte[] outputPixels = TransformHitboxPixels(
            rotatedPixels,
            rotatedWidth,
            rotatedHeight,
            sprite.HitboxHorizontalFlip,
            sprite.HitboxVerticalFlip,
            sprite.HitboxRotation,
            out int outputWidth,
            out int outputHeight
        );

        // Create the final sprite bitmap.
        var result = new WriteableBitmap(
            new PixelSize(outputWidth, outputHeight),
            new Vector(96, 96),
            PixelFormats.Bgra8888,
            AlphaFormat.Unpremul
        );

        // Copy the processed pixels into the final bitmap.
        int outputStride = checked(outputWidth * 4);

        using (var framebuffer = result.Lock())
        {
            for (int y = 0; y < outputHeight; y++)
            {
                Marshal.Copy(
                    outputPixels,
                    y * outputStride,
                    IntPtr.Add(framebuffer.Address, y * framebuffer.RowBytes),
                    outputStride
                );
            }
        }

        return result;
    }

    public void RetainAssets(IReadOnlyCollection<SpriteAsset> assets)
    {
        ArgumentNullException.ThrowIfNull(assets);

        // Collect the IDs of assets that still belong to the project.
        var activeAssetIds = new HashSet<Guid>();

        foreach (SpriteAsset asset in assets)
        {
            activeAssetIds.Add(asset.Id);
        }

        // Identify cached images that no longer belong to the project.
        var obsoleteAssetIds = new List<Guid>();

        foreach (Guid cachedAssetId in _imageCache.Keys)
        {
            if (!activeAssetIds.Contains(cachedAssetId))
            {
                obsoleteAssetIds.Add(cachedAssetId);
            }
        }

        // Remove obsolete images and their associated crop caches.
        foreach (Guid obsoleteAssetId in obsoleteAssetIds)
        {
            _imageCache.Remove(obsoleteAssetId);
        }
    }

    private byte[] GetCroppedPixels(
    SpriteAsset asset,
    SpriteData sprite)
    {
        // Ensure the original image is decoded and cached.
        byte[] sourcePixels = GetSourcePixels(asset);

        // Retrieve the cached image containing the crop cache.
        CachedImage cachedImage = _imageCache[asset.Id];

        // Describe this particular crop.
        var key = new CropCacheKey(
            sprite.SourceX,
            sprite.SourceY,
            sprite.Width,
            sprite.Height,
            sprite.AlphaThreshold
        );

        // Reuse the crop if it has already been processed.
        if (cachedImage.CropCache.TryGetValue(
            key,
            out byte[]? cachedPixels))
        {
            return cachedPixels;
        }

        // The crop does not exist yet. Process it.
        int sourceStride = checked(asset.PixelWidth * 4);
        int spriteStride = checked(sprite.Width * 4);

        byte[] spritePixels = new byte[
            checked(spriteStride * sprite.Height)
        ];

        for (int y = 0; y < sprite.Height; y++)
        {
            for (int x = 0; x < sprite.Width; x++)
            {
                int sourceIndex =
                    (sprite.SourceY + y) * sourceStride +
                    (sprite.SourceX + x) * 4;

                int destinationIndex =
                    y * spriteStride + x * 4;

                // Copy the pixel's BGRA color.
                spritePixels[destinationIndex] =
                    sourcePixels[sourceIndex];

                spritePixels[destinationIndex + 1] =
                    sourcePixels[sourceIndex + 1];

                spritePixels[destinationIndex + 2] =
                    sourcePixels[sourceIndex + 2];

                // Apply the alpha threshold.
                byte originalAlpha =
                    sourcePixels[sourceIndex + 3];

                spritePixels[destinationIndex + 3] =
                    originalAlpha == 0 || originalAlpha < sprite.AlphaThreshold
                        ? (byte)0
                        : (byte)255;
            }
        }

        // If the cache is full, remove the oldest crop.
        if (cachedImage.CropCache.Count >= MaximumCachedCropsPerImage)
        {
            CropCacheKey oldestKey = cachedImage.CropCacheOrder.Dequeue();

            cachedImage.CropCache.Remove(oldestKey);
        }

        // Store the new crop.
        cachedImage.CropCache[key] = spritePixels;
        cachedImage.CropCacheOrder.Enqueue(key);

        return spritePixels;
    }

    private static byte[] RotatePixels(
    byte[] sourcePixels,
    int width,
    int height,
    int rotation)
    {
        if (rotation == 0)
            return sourcePixels;

        int outputWidth = rotation == 90 || rotation == 270
            ? height
            : width;

        int outputHeight = rotation == 90 || rotation == 270
            ? width
            : height;

        int outputStride = checked(outputWidth * 4);

        byte[] outputPixels = new byte[
            checked(outputStride * outputHeight)
        ];

        for (int y = 0; y < outputHeight; y++)
        {
            for (int x = 0; x < outputWidth; x++)
            {
                int sourceX;
                int sourceY;

                switch (rotation)
                {
                    case 90:
                        // 90 degrees clockwise.
                        sourceX = y;
                        sourceY = height - 1 - x;
                        break;

                    case 180:
                        sourceX = width - 1 - x;
                        sourceY = height - 1 - y;
                        break;

                    case 270:
                        // 270 degrees clockwise.
                        sourceX = width - 1 - y;
                        sourceY = x;
                        break;

                    default:
                        throw new InvalidOperationException(
                            "Unsupported sprite rotation angle."
                        );
                }

                int sourceIndex =
                    (sourceY * width + sourceX) * 4;

                int destinationIndex =
                    y * outputStride + x * 4;

                // Copy all four BGRA channels.
                Array.Copy(
                    sourcePixels,
                    sourceIndex,
                    outputPixels,
                    destinationIndex,
                    4
                );
            }
        }

        return outputPixels;
    }

    private static byte[] TransformHitboxPixels(
    byte[] sourcePixels,
    int width,
    int height,
    bool horizontalFlip,
    bool verticalFlip,
    int rotation,
    out int outputWidth,
    out int outputHeight)
    {
        if (rotation != 0 &&
            rotation != 90 &&
            rotation != 180 &&
            rotation != 270)
        {
            throw new InvalidOperationException(
                "Invalid hitbox rotation angle."
            );
        }

        outputWidth = rotation == 90 || rotation == 270
            ? height
            : width;

        outputHeight = rotation == 90 || rotation == 270
            ? width
            : height;

        byte[] outputPixels = new byte[
            checked(outputWidth * outputHeight * 4)
        ];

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
                            "Invalid hitbox rotation angle."
                        );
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
                    4
                );
            }
        }

        return outputPixels;
    }

    private byte[] GetSourcePixels(SpriteAsset asset)
    {
        // Check whether this asset is already cached.
        if (_imageCache.TryGetValue(asset.Id, out CachedImage? cachedImage))
        {
            // Reuse the cached data if the asset has not changed.
            if (ReferenceEquals(cachedImage.PngData, asset.PngData) &&
                cachedImage.Width == asset.PixelWidth &&
                cachedImage.Height == asset.PixelHeight)
            {
                return cachedImage.Pixels;
            }
        }

        // Decode the original PNG.
        using var stream = new MemoryStream(asset.PngData);
        using var originalBitmap = new Bitmap(stream);

        // Make sure the decoded image matches the stored dimensions.
        if (originalBitmap.PixelSize.Width != asset.PixelWidth ||
            originalBitmap.PixelSize.Height != asset.PixelHeight)
        {
            throw new InvalidOperationException(
                "Decoded image dimensions do not match the sprite asset."
            );
        }

        // Create a normalized pixel buffer using BGRA format.
        using var normalizedBitmap = new WriteableBitmap(
            originalBitmap.PixelSize,
            new Vector(96, 96),
            PixelFormats.Bgra8888,
            AlphaFormat.Unpremul
        );

        // Copy the original image into that buffer.
        using (var framebuffer = normalizedBitmap.Lock())
        {
            originalBitmap.CopyPixels(framebuffer);
        }

        // Read the normalized image into a managed byte array.
        int sourceStride = checked(asset.PixelWidth * 4);

        byte[] sourcePixels = new byte[
            checked(sourceStride * asset.PixelHeight)
        ];

        using (var framebuffer = normalizedBitmap.Lock())
        {
            for (int y = 0; y < asset.PixelHeight; y++)
            {
                Marshal.Copy(
                    IntPtr.Add(framebuffer.Address, y * framebuffer.RowBytes),
                    sourcePixels,
                    y * sourceStride,
                    sourceStride
                );
            }
        }

        // Store the decoded pixels in the cache.
        _imageCache[asset.Id] = new CachedImage
        {
            PngData = asset.PngData,
            Width = asset.PixelWidth,
            Height = asset.PixelHeight,
            Pixels = sourcePixels
        };

        return sourcePixels;
    }
}