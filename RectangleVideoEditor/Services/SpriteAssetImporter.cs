using System;
using System.IO;
using Avalonia.Media.Imaging;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

public class SpriteAssetImporter
{
    public SpriteAsset Import(string filePath, Project project)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(project);

        if (!File.Exists(filePath))
            throw new FileNotFoundException(
                "The sprite image file could not be found.",
                filePath
            );

        if (project.Paths == null)
            throw new InvalidOperationException(
                "The project paths have not been initialized."
            );

        string spriteDirectory = project.Paths.SpritesDirectory;

        if (!Directory.Exists(spriteDirectory))
            throw new DirectoryNotFoundException(
                "The project's sprite directory does not exist."
            );

        using var stream = File.OpenRead(filePath);
        using var bitmap = new Bitmap(stream);

        using var pngStream = new MemoryStream();
        bitmap.Save(pngStream, PngBitmapEncoderOptions.Default);

        Guid assetId = Guid.NewGuid();

        string assetFilePath = Path.Combine(
            spriteDirectory,
            $"{assetId}.png"
        );

        File.WriteAllBytes(assetFilePath, pngStream.ToArray());

        return new SpriteAsset
        {
            Id = Guid.NewGuid(),
            Name = Path.GetFileNameWithoutExtension(filePath),
            PixelWidth = bitmap.PixelSize.Width,
            PixelHeight = bitmap.PixelSize.Height,
            PngData = pngStream.ToArray()
        };
    }
}