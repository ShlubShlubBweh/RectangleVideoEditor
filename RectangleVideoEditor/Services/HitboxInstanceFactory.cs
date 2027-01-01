using System;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services;

/// <summary>
/// Creates initialized hitbox instances from effect metadata.
/// </summary>
public static class HitboxInstanceFactory
{
    /// <summary>
    /// Creates a hitbox instance using its metadata defaults.
    /// </summary>
    public static Hitbox Create(EffectHitboxMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        return new Hitbox
        {
            OriginX = metadata.OriginX,
            OriginY = metadata.OriginY,

            BodyOffsetX = metadata.BodyOffsetX,
            BodyOffsetY = metadata.BodyOffsetY,

            BodyWidth = metadata.BodyWidth,
            BodyHeight = metadata.BodyHeight,
            BodySizingMode = metadata.BodySizingMode,

            Rotation = metadata.Rotation,

            HorizontalFlip = metadata.HorizontalFlip,
            VerticalFlip = metadata.VerticalFlip,

            ClipToBody = metadata.ClipToBody
        };
    }
}