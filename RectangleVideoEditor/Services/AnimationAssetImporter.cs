
using System;
using System.IO;
using System.Text.Json;
using Avalonia.Media.Imaging;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

public class AnimationAssetImporter
{
    public AnimationAsset Import(
        string imageFilePath,
        string metadataFilePath,
        Project project)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imageFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(metadataFilePath);
        ArgumentNullException.ThrowIfNull(project);

        if (!File.Exists(imageFilePath))
        {
            throw new FileNotFoundException(
                "The animation atlas image file could not be found.",
                imageFilePath
            );
        }

        if (!File.Exists(metadataFilePath))
        {
            throw new FileNotFoundException(
                "The animation metadata file could not be found.",
                metadataFilePath
            );
        }

        if (project.Paths == null)
        {
            throw new InvalidOperationException(
                "The project paths have not been initialized."
            );
        }

        string animationDirectory = project.Paths.AnimationsDirectory;

        if (!Directory.Exists(animationDirectory))
        {
            throw new DirectoryNotFoundException(
                "The project's sprite directory does not exist."
            );
        }

        // Read and validate the complete JSON metadata.
        string metadataJson = File.ReadAllText(metadataFilePath);

        using (JsonDocument document = JsonDocument.Parse(metadataJson))
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(
                    "The animation metadata must have a JSON object as its root."
                );
            }
        }

        // Decode the atlas image and encode it as PNG.
        byte[] pngData;
        int pixelWidth;
        int pixelHeight;

        using (var stream = File.OpenRead(imageFilePath))
        using (var bitmap = new Bitmap(stream))
        using (var pngStream = new MemoryStream())
        {
            bitmap.Save(pngStream, PngBitmapEncoderOptions.Default);

            pngData = pngStream.ToArray();
            pixelWidth = bitmap.PixelSize.Width;
            pixelHeight = bitmap.PixelSize.Height;
        }

        Guid assetId = Guid.NewGuid();

        string assetFilePath = Path.Combine(
            animationDirectory,
            $"{assetId}.png"
        );

        File.WriteAllBytes(assetFilePath, pngData);

        return new AnimationAsset
        {
            Id = assetId,
            Name = Path.GetFileNameWithoutExtension(imageFilePath),
            PixelWidth = pixelWidth,
            PixelHeight = pixelHeight,
            PngData = pngData,
            MetadataJson = metadataJson
        };
    }
}
