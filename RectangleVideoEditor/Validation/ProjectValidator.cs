using System;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services.Audio;

namespace RectangleVideoEditor.Validation;

internal class ProjectValidator
{
    public const int MinimumProjectWidth = 1;
    public const int MinimumProjectHeight = 1;
    public const int RequiredPaletteColorsLength = 4;
    public const int MinimumRectangleWidth = 1;
    public const int MinimumRectangleHeight = 1;
    public const int MinimumSpriteWidth = 1;
    public const int MaximumSpriteWidth = 32;
    public const int MinimumSpriteHeight = 1;
    public const int MaximumSpriteHeight = 32;
    public const int MinimumFramesPerSecond = 1;
    
    // The limits of rectangles per frame and sprites per frame
    // are only enforced for ProcessedFrame objects. Source
    // frames are still allowed to break these limits.
    public const int MaximumRectanglesPerFrame = 512;
    public const int MaximumSpritesPerFrame = 8;

    public List<string> Validate(Project project)
    {
        var errors = new List<string>();

        // Validate timeline tracks.
        var trackIds = new HashSet<Guid>();
        var tracksById = new Dictionary<Guid, TimelineTrack>();

        if (project.Tracks == null)
        {
            errors.Add("Project tracks cannot be null.");
        }
        else
        {
            for (int trackIndex = 0;
                 trackIndex < project.Tracks.Count;
                 trackIndex++)
            {
                var track = project.Tracks[trackIndex];

                if (track == null)
                {
                    errors.Add($"Timeline track {trackIndex} is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(track.Name))
                {
                    errors.Add(
                        $"Timeline track {trackIndex} has an invalid name."
                    );
                }

                if (track.Id == System.Guid.Empty)
                {
                    errors.Add($"Timeline track {trackIndex} has an empty ID.");
                }

                if (!trackIds.Add(track.Id))
                {
                    errors.Add($"Timeline track {trackIndex} has a duplicate ID.");
                }

                if (track.Id != Guid.Empty)
                {
                    tracksById.TryAdd(track.Id, track);
                }

                if (track.Type != TimelineTrackType.Video &&
                    track.Type != TimelineTrackType.Audio)
                {
                    errors.Add($"Timeline track {trackIndex} has an invalid type.");
                }
            }
        }


        // Validate timeline markers.
        if (project.TimelineMarkers == null)
        {
            errors.Add("Project timeline markers cannot be null.");
        }
        else
        {
            var markerIds = new HashSet<Guid>();
            var markerCreationOrders = new HashSet<long>();

            long maximumCreationOrder = -1;

            for (int markerIndex = 0;
                 markerIndex < project.TimelineMarkers.Count;
                 markerIndex++)
            {
                var marker = project.TimelineMarkers[markerIndex];

                if (marker == null)
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} is null."
                    );
                    continue;
                }

                if (marker.Id == Guid.Empty)
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has an empty ID."
                    );
                }

                if (!markerIds.Add(marker.Id))
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has a duplicate ID."
                    );
                }

                if (string.IsNullOrWhiteSpace(marker.Name))
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has an invalid name."
                    );
                }

                if (marker.Frame < 0)
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has a negative frame."
                    );
                }

                if (marker.CreationOrder < 0)
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has an invalid creation order."
                    );
                }

                if (!markerCreationOrders.Add(marker.CreationOrder))
                {
                    errors.Add(
                        $"Timeline marker {markerIndex} has a duplicate creation order."
                    );
                }

                maximumCreationOrder = Math.Max(
                    maximumCreationOrder,
                    marker.CreationOrder
                );
            }

            if (project.NextTimelineMarkerCreationOrder < 0)
            {
                errors.Add(
                    "The next timeline marker creation order cannot be negative."
                );
            }
            else if (
                project.NextTimelineMarkerCreationOrder <= maximumCreationOrder
            )
            {
                errors.Add(
                    "The next timeline marker creation order must be greater than every existing marker creation order."
                );
            }
        }


        // Validate timeline effect track references.
        if (project.TimelineEffects == null)
        {
            errors.Add("Project timeline effects cannot be null.");
        }
        else
        {
            var effectIds = new HashSet<Guid>();
            for (int effectIndex = 0;
                 effectIndex < project.TimelineEffects.Count;
                 effectIndex++)
            {
                var effect = project.TimelineEffects[effectIndex];

                if (effect == null)
                {
                    errors.Add($"Timeline effect {effectIndex} is null.");
                    continue;
                }

                if (effect.Id == Guid.Empty)
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} has an empty ID."
                    );
                }

                if (!effectIds.Add(effect.Id))
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} has a duplicate ID."
                    );
                }

                if (effect.StartFrame < 0)
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} has a negative start frame."
                    );
                }

                if (effect.DurationFrames < 1)
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} has an invalid duration."
                    );
                }

                if (!trackIds.Contains(effect.TrackId))
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} references a missing track."
                    );
                }
                else if (
                    tracksById.TryGetValue(effect.TrackId, out var referencedTrack) &&
                    referencedTrack.Type != TimelineTrackType.Video)
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} references a non-video track."
                    );
                }

                // Validate effect parameters.
                if (effect.Parameters == null)
                {
                    errors.Add(
                        $"Timeline effect {effectIndex} has a null parameter dictionary."
                    );
                }
                else
                {
                    foreach (var parameter in effect.Parameters)
                    {
                        if (string.IsNullOrWhiteSpace(parameter.Key))
                        {
                            errors.Add(
                                $"Timeline effect {effectIndex} has an invalid parameter name."
                            );
                        }

                        if (double.IsNaN(parameter.Value) ||
                            double.IsInfinity(parameter.Value))
                        {
                            errors.Add(
                                $"Timeline effect {effectIndex} has a non-finite parameter value."
                            );
                        }
                    }
                }
            }
        }

        // Validate timeline audio clips.
        if (project.TimelineAudioClips == null)
        {
            errors.Add("Project timeline audio clips cannot be null.");
        }
        else
        {
            var audioClipIds = new HashSet<Guid>();

            for (int clipIndex = 0;
                 clipIndex < project.TimelineAudioClips.Count;
                 clipIndex++)
            {
                var clip = project.TimelineAudioClips[clipIndex];

                if (clip == null)
                {
                    errors.Add($"Timeline audio clip {clipIndex} is null.");
                    continue;
                }

                if (clip.Id == Guid.Empty)
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} has an empty ID."
                    );
                }

                if (!audioClipIds.Add(clip.Id))
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} has a duplicate ID."
                    );
                }

                if (clip.StartFrame < 0)
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} has a negative start frame."
                    );
                }

                if (clip.DurationFrames < 1)
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} has an invalid duration."
                    );
                }

                bool audioAssetExists = false;

                if (project.AudioAssets != null)
                {
                    foreach (var asset in project.AudioAssets)
                    {
                        if (asset == null)
                            continue;

                        if (asset.Id == clip.AudioAssetId)
                        {
                            audioAssetExists = true;
                            break;
                        }
                    }
                }

                if (!audioAssetExists)
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} references a missing audio asset."
                    );
                }

                bool audioTrackExists = false;

                if (project.Tracks != null)
                {
                    foreach (var track in project.Tracks)
                    {
                        if (track == null)
                            continue;

                        if (track.Id == clip.TrackId &&
                            track.Type == TimelineTrackType.Audio)
                        {
                            audioTrackExists = true;
                            break;
                        }
                    }
                }

                if (!audioTrackExists)
                {
                    errors.Add(
                        $"Timeline audio clip {clipIndex} references a missing or non-audio track."
                    );
                }
            }
        }

        // Validate audio assets.
        if (project.AudioAssets == null)
        {
            errors.Add("Project audio assets cannot be null.");
        }
        else
        {
            var audioAssetIds = new HashSet<Guid>();
            var audioAssetPaths = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            for (int assetIndex = 0;
                 assetIndex < project.AudioAssets.Count;
                 assetIndex++)
            {
                var asset = project.AudioAssets[assetIndex];

                if (asset == null)
                {
                    errors.Add($"Audio asset {assetIndex} is null.");
                    continue;
                }

                if (asset.Id == Guid.Empty)
                {
                    errors.Add(
                        $"Audio asset {assetIndex} has an empty ID."
                    );
                }

                if (!audioAssetIds.Add(asset.Id))
                {
                    errors.Add(
                        $"Audio asset {assetIndex} has a duplicate ID."
                    );
                }

                if (string.IsNullOrWhiteSpace(asset.Name))
                {
                    errors.Add(
                        $"Audio asset {assetIndex} has an empty name."
                    );
                }

                if (string.IsNullOrWhiteSpace(asset.RelativePath))
                {
                    errors.Add(
                        $"Audio asset {assetIndex} has an invalid relative path."
                    );
                }
                else
                {
                    string normalizedPath = asset.RelativePath.Replace('\\', '/');

                    if (!normalizedPath.StartsWith(
                        AudioImportSettings.AudioAssetsRelativeDirectory + "/",
                        StringComparison.OrdinalIgnoreCase) ||
                        normalizedPath.Split('/').Contains(".."))
                    {
                        errors.Add(
                            $"Audio asset {assetIndex} has an invalid relative path."
                        );
                    }
                    else if (!audioAssetPaths.Add(normalizedPath))
                    {
                        errors.Add(
                            $"Audio asset {assetIndex} references a path already used by another audio asset."
                        );
                    }
                }
            }
        }


        // Validate animation assets.
        if (project.AnimationAssets == null)
        {
            errors.Add("Project animation assets cannot be null.");
        }
        else
        {
            var animationAssetIds = new HashSet<Guid>();

            for (int assetIndex = 0;
                 assetIndex < project.AnimationAssets.Count;
                 assetIndex++)
            {
                var asset = project.AnimationAssets[assetIndex];

                if (asset == null)
                {
                    errors.Add($"Animation asset {assetIndex} is null.");
                    continue;
                }

                if (asset.Id == Guid.Empty)
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has an empty ID."
                    );
                }

                if (!animationAssetIds.Add(asset.Id))
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has a duplicate ID."
                    );
                }

                if (project.SpriteAssets != null &&
                    project.SpriteAssets.Any(sprite =>
                        sprite != null && sprite.Id == asset.Id))
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has an ID already used by a sprite asset."
                    );
                }

                if (string.IsNullOrWhiteSpace(asset.Name))
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has an empty name."
                    );
                }

                if (asset.PixelWidth < 1 || asset.PixelHeight < 1)
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has invalid image dimensions."
                    );
                }

                if (asset.PngData == null || asset.PngData.Length == 0)
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has no image data."
                    );
                }

                if (string.IsNullOrWhiteSpace(asset.MetadataJson))
                {
                    errors.Add(
                        $"Animation asset {assetIndex} has empty metadata."
                    );
                }
                else
                {
                    try
                    {
                        using JsonDocument metadata =
                            JsonDocument.Parse(asset.MetadataJson);

                        if (metadata.RootElement.ValueKind != JsonValueKind.Object)
                        {
                            errors.Add(
                                $"Animation asset {assetIndex} metadata must be a JSON object."
                            );
                        }
                        else if (
                            !metadata.RootElement.TryGetProperty(
                                "frames",
                                out JsonElement frames
                            ) ||
                            frames.ValueKind != JsonValueKind.Array ||
                            frames.GetArrayLength() == 0
                        )
                        {
                            errors.Add(
                                $"Animation asset {assetIndex} metadata must contain a non-empty frames array."
                            );
                        }
                        else
                        {
                            int frameIndex = 0;

                            foreach (JsonElement frame in frames.EnumerateArray())
                            {
                                if (frame.ValueKind != JsonValueKind.Object)
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} must be a JSON object."
                                    );

                                    frameIndex++;
                                    continue;
                                }
                                else if (
                                    !frame.TryGetProperty("duration", out JsonElement duration) ||
                                    duration.ValueKind != JsonValueKind.Number ||
                                    !duration.TryGetInt32(out int durationMilliseconds) ||
                                    durationMilliseconds < 1
                                )
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has an invalid duration."
                                    );
                                }

                                if (!frame.TryGetProperty("frame", out JsonElement frameRectangle) ||
                                    frameRectangle.ValueKind != JsonValueKind.Object)
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has an invalid atlas rectangle."
                                    );
                                }
                                else
                                {
                                    bool validCoordinates =
                                        frameRectangle.TryGetProperty("x", out JsonElement x) &&
                                        x.TryGetInt32(out int xValue) &&
                                        xValue >= 0 &&
                                        frameRectangle.TryGetProperty("y", out JsonElement y) &&
                                        y.TryGetInt32(out int yValue) &&
                                        yValue >= 0;

                                    bool validDimensions =
                                        frameRectangle.TryGetProperty("w", out JsonElement width) &&
                                        width.TryGetInt32(out int widthValue) &&
                                        widthValue > 0 &&
                                        frameRectangle.TryGetProperty("h", out JsonElement height) &&
                                        height.TryGetInt32(out int heightValue) &&
                                        heightValue > 0;

                                    if (!validCoordinates || !validDimensions)
                                    {
                                        errors.Add(
                                            $"Animation asset {assetIndex}, frame {frameIndex} has invalid atlas rectangle dimensions or coordinates."
                                        );
                                    }

                                    else
                                    {
                                        xValue = frameRectangle.GetProperty("x").GetInt32();
                                        yValue = frameRectangle.GetProperty("y").GetInt32();
                                        widthValue = frameRectangle.GetProperty("w").GetInt32();
                                        heightValue = frameRectangle.GetProperty("h").GetInt32();

                                        if ((long)xValue + widthValue > asset.PixelWidth ||
                                            (long)yValue + heightValue > asset.PixelHeight)
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, frame {frameIndex} extends beyond the atlas image boundaries."
                                            );
                                        }
                                    }
                                }

                                if (!frame.TryGetProperty("sourceSize", out JsonElement sourceSize) ||
                                    sourceSize.ValueKind != JsonValueKind.Object)
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has an invalid source size."
                                    );
                                }
                                else if (
                                    !sourceSize.TryGetProperty("w", out JsonElement sourceWidth) ||
                                    !sourceWidth.TryGetInt32(out int sourceWidthValue) ||
                                    sourceWidthValue < 1 ||
                                    !sourceSize.TryGetProperty("h", out JsonElement sourceHeight) ||
                                    !sourceHeight.TryGetInt32(out int sourceHeightValue) ||
                                    sourceHeightValue < 1
                                )
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has invalid source size dimensions."
                                    );
                                }

                                // Validate the trimmed sprite rectangle.
                                if (!frame.TryGetProperty("spriteSourceSize", out JsonElement spriteSourceSize) ||
                                    spriteSourceSize.ValueKind != JsonValueKind.Object)
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has an invalid sprite source size."
                                    );
                                }
                                else if (
                                    !spriteSourceSize.TryGetProperty("x", out JsonElement sourceX) ||
                                    !sourceX.TryGetInt32(out int sourceXValue) ||
                                    sourceXValue < 0 ||
                                    !spriteSourceSize.TryGetProperty("y", out JsonElement sourceY) ||
                                    !sourceY.TryGetInt32(out int sourceYValue) ||
                                    sourceYValue < 0
                                )
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has invalid sprite source coordinates."
                                    );
                                }
                                else if (
                                    !spriteSourceSize.TryGetProperty("w", out JsonElement sourceWidthTrimmed) ||
                                    !sourceWidthTrimmed.TryGetInt32(out int sourceWidthTrimmedValue) ||
                                    sourceWidthTrimmedValue < 1 ||
                                    !spriteSourceSize.TryGetProperty("h", out JsonElement sourceHeightTrimmed) ||
                                    !sourceHeightTrimmed.TryGetInt32(out int sourceHeightTrimmedValue) ||
                                    sourceHeightTrimmedValue < 1
                                )
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex}, frame {frameIndex} has invalid sprite source dimensions."
                                    );
                                }

                                // Check whether the trimmed sprite fits within its original canvas.
                                if (
                                    frame.TryGetProperty("sourceSize", out JsonElement originalSize) &&
                                    originalSize.ValueKind == JsonValueKind.Object &&
                                    originalSize.TryGetProperty("w", out JsonElement originalWidth) &&
                                    originalWidth.TryGetInt32(out int originalWidthValue) &&
                                    originalWidthValue > 0 &&
                                    originalSize.TryGetProperty("h", out JsonElement originalHeight) &&
                                    originalHeight.TryGetInt32(out int originalHeightValue) &&
                                    originalHeightValue > 0 &&
                                    frame.TryGetProperty("spriteSourceSize", out JsonElement trimmedSize) &&
                                    trimmedSize.ValueKind == JsonValueKind.Object &&
                                    trimmedSize.TryGetProperty("x", out JsonElement trimmedX) &&
                                    trimmedX.TryGetInt32(out int trimmedXValue) &&
                                    trimmedXValue >= 0 &&
                                    trimmedSize.TryGetProperty("y", out JsonElement trimmedY) &&
                                    trimmedY.TryGetInt32(out int trimmedYValue) &&
                                    trimmedYValue >= 0 &&
                                    trimmedSize.TryGetProperty("w", out JsonElement trimmedWidth) &&
                                    trimmedWidth.TryGetInt32(out int trimmedWidthValue) &&
                                    trimmedWidthValue > 0 &&
                                    trimmedSize.TryGetProperty("h", out JsonElement trimmedHeight) &&
                                    trimmedHeight.TryGetInt32(out int trimmedHeightValue) &&
                                    trimmedHeightValue > 0
                                )
                                {
                                    if (
                                        (long)trimmedXValue + trimmedWidthValue > originalWidthValue ||
                                        (long)trimmedYValue + trimmedHeightValue > originalHeightValue
                                    )
                                    {
                                        errors.Add(
                                            $"Animation asset {assetIndex}, frame {frameIndex} has a trimmed sprite rectangle that extends beyond its original canvas."
                                        );
                                    }
                                }

                                // Validate the rotated property.
                                bool isRotated = false;

                                if (frame.TryGetProperty("rotated", out JsonElement rotated))
                                {
                                    if (rotated.ValueKind != JsonValueKind.True &&
                                        rotated.ValueKind != JsonValueKind.False)
                                    {
                                        errors.Add(
                                            $"Animation asset {assetIndex}, frame {frameIndex} has an invalid rotated property."
                                        );
                                    }
                                    else
                                    {
                                        isRotated = rotated.GetBoolean();
                                    }
                                }

                                // Check whether atlas dimensions match the trimmed sprite dimensions.
                                if (
                                    frame.TryGetProperty("frame", out JsonElement atlasRectangle) &&
                                    atlasRectangle.ValueKind == JsonValueKind.Object &&
                                    atlasRectangle.TryGetProperty("w", out JsonElement atlasFrameWidth) &&
                                    atlasFrameWidth.TryGetInt32(out int atlasFrameWidthValue) &&
                                    atlasFrameWidthValue > 0 &&
                                    atlasRectangle.TryGetProperty("h", out JsonElement atlasFrameHeight) &&
                                    atlasFrameHeight.TryGetInt32(out int atlasFrameHeightValue) &&
                                    atlasFrameHeightValue > 0 &&
                                    frame.TryGetProperty("spriteSourceSize", out JsonElement trimmedRectangle) &&
                                    trimmedRectangle.ValueKind == JsonValueKind.Object &&
                                    trimmedRectangle.TryGetProperty("w", out JsonElement trimmedFrameWidth) &&
                                    trimmedFrameWidth.TryGetInt32(out int trimmedFrameWidthValue) &&
                                    trimmedFrameWidthValue > 0 &&
                                    trimmedRectangle.TryGetProperty("h", out JsonElement trimmedFrameHeight) &&
                                    trimmedFrameHeight.TryGetInt32(out int trimmedFrameHeightValue) &&
                                    trimmedFrameHeightValue > 0
                                )
                                {
                                    bool dimensionsMatch = isRotated
                                        ? atlasFrameWidthValue == trimmedFrameHeightValue &&
                                          atlasFrameHeightValue == trimmedFrameWidthValue
                                        : atlasFrameWidthValue == trimmedFrameWidthValue &&
                                          atlasFrameHeightValue == trimmedFrameHeightValue;

                                    if (!dimensionsMatch)
                                    {
                                        errors.Add(
                                            $"Animation asset {assetIndex}, frame {frameIndex} has inconsistent atlas and trimmed sprite dimensions."
                                        );
                                    }
                                }

                                frameIndex++;
                            }

                            // Validate atlas metadata.
                            if (!metadata.RootElement.TryGetProperty("meta", out JsonElement meta) ||
                                meta.ValueKind != JsonValueKind.Object)
                            {
                                errors.Add(
                                    $"Animation asset {assetIndex} has invalid atlas metadata."
                                );
                            }
                            else if (
                                !meta.TryGetProperty("size", out JsonElement atlasSize) ||
                                atlasSize.ValueKind != JsonValueKind.Object
                            )
                            {
                                errors.Add(
                                    $"Animation asset {assetIndex} has invalid atlas size."
                                );
                            }
                            else if (
                                !atlasSize.TryGetProperty("w", out JsonElement atlasWidth) ||
                                !atlasWidth.TryGetInt32(out int atlasWidthValue) ||
                                atlasWidthValue < 1 ||
                                !atlasSize.TryGetProperty("h", out JsonElement atlasHeight) ||
                                !atlasHeight.TryGetInt32(out int atlasHeightValue) ||
                                atlasHeightValue < 1
                            )
                            {
                                errors.Add(
                                    $"Animation asset {assetIndex} has invalid atlas dimensions."
                                );
                            }
                            else if (
                                atlasWidthValue != asset.PixelWidth ||
                                atlasHeightValue != asset.PixelHeight
                            )
                            {
                                errors.Add(
                                    $"Animation asset {assetIndex} metadata dimensions do not match its atlas image dimensions."
                                );
                            }

                            // Validate animation frame tags.
                            if (metadata.RootElement.TryGetProperty("meta", out JsonElement tagMeta) &&
                                tagMeta.ValueKind == JsonValueKind.Object &&
                                tagMeta.TryGetProperty("frameTags", out JsonElement frameTags))
                            {
                                if (frameTags.ValueKind != JsonValueKind.Array)
                                {
                                    errors.Add(
                                        $"Animation asset {assetIndex} has an invalid frame tags array."
                                    );
                                }
                                else
                                {
                                    var tagNames = new HashSet<string>();
                                    int tagIndex = 0;
                                    int frameCount = frames.GetArrayLength();

                                    foreach (JsonElement tag in frameTags.EnumerateArray())
                                    {
                                        if (tag.ValueKind != JsonValueKind.Object)
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, tag {tagIndex} must be a JSON object."
                                            );

                                            tagIndex++;
                                            continue;
                                        }

                                        // Validate tag name.
                                        if (!tag.TryGetProperty("name", out JsonElement tagName) ||
                                            tagName.ValueKind != JsonValueKind.String ||
                                            string.IsNullOrWhiteSpace(tagName.GetString()))
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, tag {tagIndex} has an invalid name."
                                            );
                                        }
                                        else if (!tagNames.Add(tagName.GetString()!))
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, tag {tagIndex} has a duplicate name."
                                            );
                                        }

                                        // Validate frame range.
                                        if (
                                            !tag.TryGetProperty("from", out JsonElement tagFrom) ||
                                            !tagFrom.TryGetInt32(out int fromValue) ||
                                            fromValue < 0 ||
                                            !tag.TryGetProperty("to", out JsonElement tagTo) ||
                                            !tagTo.TryGetInt32(out int toValue) ||
                                            toValue < 0 ||
                                            fromValue > toValue ||
                                            toValue >= frameCount
                                        )
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, tag {tagIndex} has an invalid frame range."
                                            );
                                        }

                                        // Validate playback direction.
                                        if (
                                            !tag.TryGetProperty("direction", out JsonElement direction) ||
                                            direction.ValueKind != JsonValueKind.String ||
                                            (direction.GetString() != "forward" &&
                                             direction.GetString() != "reverse" &&
                                             direction.GetString() != "pingpong")
                                        )
                                        {
                                            errors.Add(
                                                $"Animation asset {assetIndex}, tag {tagIndex} has an invalid playback direction."
                                            );
                                        }

                                        // Validate repeat count.
                                        // As of december 2026, Aseprite stores repeat values as string.
                                        // This block supports both strings and numbers, just in case.
                                        if (tag.TryGetProperty("repeat", out JsonElement repeat))
                                        {
                                            bool validRepeat = false;
                                            int repeatValue = -1;

                                            if (repeat.ValueKind == JsonValueKind.String)
                                            {
                                                validRepeat = int.TryParse(
                                                    repeat.GetString(),
                                                    System.Globalization.NumberStyles.Integer,
                                                    System.Globalization.CultureInfo.InvariantCulture,
                                                    out repeatValue
                                                );
                                            }
                                            else if (repeat.ValueKind == JsonValueKind.Number)
                                            {
                                                validRepeat = repeat.TryGetInt32(out repeatValue);
                                            }

                                            if (!validRepeat || repeatValue < 0)
                                            {
                                                errors.Add(
                                                    $"Animation asset {assetIndex}, tag {tagIndex} has an invalid repeat count."
                                                );
                                            }
                                        }

                                        tagIndex++;
                                    }
                                }
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        errors.Add(
                            $"Animation asset {assetIndex} has invalid JSON metadata."
                        );
                    }
                }
            }
        }

        // Validate project dimensions
        if (project.Width < MinimumProjectWidth)
            errors.Add("Project width must be greater than zero.");

        if (project.Height < MinimumProjectHeight)
            errors.Add("Project height must be greater than zero.");

        // Validate frame rate
        if (project.FramesPerSecond < MinimumFramesPerSecond)
        {
            errors.Add("Project frame rate must be greater than zero.");
        }

        // Validate palette
        if (project.Palette == null)
        {
            errors.Add("Project palette cannot be null.");
        }
        else if (project.Palette.PaletteColors == null ||
                project.Palette.PaletteColors.Length != RequiredPaletteColorsLength)
        {
            errors.Add("Project palette must contain exactly 4 colors.");
        }

        // Validate frames
        for (int frameIndex = 0; frameIndex < project.Frames.Count; frameIndex++)
        {
            var frame = project.Frames[frameIndex];

            if (frame == null)
            {
                errors.Add($"Frame {frameIndex} is null.");
                continue;
            }

            // Validate drawing commands
            for (int commandIndex = 0;
                 commandIndex < frame.Commands.Count;
                 commandIndex++)
            {
                var command = frame.Commands[commandIndex];

                if (command == null)
                {
                    errors.Add(
                        $"Drawing command {commandIndex} in frame {frameIndex} is null."
                    );
                    continue;
                }

                switch (command)
                {
                    case RectangleData rectangle:
                        ValidateRectangle(
                            rectangle,
                            frameIndex,
                            commandIndex,
                            errors
                        );
                        break;

                    case SpriteData sprite:
                        ValidateSprite(
                            sprite,
                            project,
                            frameIndex,
                            commandIndex,
                            errors
                        );
                        break;

                    default:
                        errors.Add(
                            $"Frame {frameIndex} contains an unsupported drawing command type: {command.GetType().Name}."
                        );
                        break;
                }
            }
        }

        return errors;
    }

    private static void ValidateRectangle(
        RectangleData rectangle,
        int frameIndex,
        int commandIndex,
        List<string> errors)
    {
        if (rectangle.Width < MinimumRectangleWidth ||
            rectangle.Height < MinimumRectangleHeight)
        {
            errors.Add(
                $"Rectangle command {commandIndex} in frame {frameIndex} has invalid dimensions."
            );
        }

        if (rectangle.ColorIndex < 0 ||
            rectangle.ColorIndex >= RequiredPaletteColorsLength)
        {
            errors.Add(
                $"Rectangle command {commandIndex} in frame {frameIndex} has an invalid color index."
            );
        }
    }
    private static void ValidateSprite(
            SpriteData sprite,
            Project project,
            int frameIndex,
            int commandIndex,
            List<string> errors)
    {
        if (sprite.Width < MinimumSpriteWidth ||
            sprite.Width > MaximumSpriteWidth ||
            sprite.Height < MinimumSpriteHeight ||
            sprite.Height > MaximumSpriteHeight)
        {
            errors.Add(
                $"Sprite command {commandIndex} in frame {frameIndex} has invalid dimensions."
            );
        }

        SpriteAsset? asset =
            project.SpriteAssets.Find(candidate => candidate.Id == sprite.AssetId)
            ?? project.AnimationAssets.Find(candidate => candidate.Id == sprite.AssetId);

        if (asset == null)
        {
            errors.Add(
                $"Sprite command {commandIndex} in frame {frameIndex} references a missing sprite asset."
            );
            return;
        }

        // No out-of-bounds crop check, since it's implemented
        // in Processing/FrameProcessor's ClipSprite method.
    }
}