using System;
using System.Collections.Generic;
namespace RectangleVideoEditor.Models;

/// <summary>
/// Provides project and timeline information to an effect script.
/// </summary>
public class EffectDrawContext
{
    public int Fps { get; init; }

    public int CanvasWidth { get; init; }

    public int CanvasHeight { get; init; }

    /// <summary>
    /// The current frame number in the project timeline.
    /// </summary>
    public int CurrentFrame { get; init; }

    /// <summary>
    /// The current frame number relative to the start of the effect.
    /// </summary>
    public int EffectFrame { get; init; }

    /// <summary>
    /// The current hitbox configuration of the effect instance.
    /// </summary>
    public Hitbox Hitbox { get; init; } = new();

    /// <summary>
    /// The rectangle color palette of the current project.
    /// </summary>
    public IReadOnlyList<ProjectColor> Colors { get; init; } =
        Array.Empty<ProjectColor>();
}