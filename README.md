A video editor meant to create videos bound by Skare restrictions (see below)

## What is Skare?

"Skare" represents an ensemble of restrictions for video output.
These restrictions are meant to guide creativity towards a characteristic aesthetic. 

The Skare restriction set was mainly inspired by : 
- The artist "Koronba", notably their works like [Kurage](https://www.youtube.com/watch?v=pskoRCJytR8) or [Lamprey Hole](https://www.youtube.com/watch?v=2RmhTbVinV4) ; minimalist aesthetics, pixel art, and prominent use of simple rectangular shapes with basic colors.
- Chiptune music and its restrictions.

## Skare restrictions

Skare doesn't restrict video resolution, though its other restrictions encourage using smaller resolutions.

For each video frame, Skare only allows to draw two kinds of objects on screen, each with their own restrictions, detailed below.

### Rectangle

A rectangular shape that can be drawn on screen, fully filled with a single color.

1. There cannot be more than 512 instances of rectangles drawn upon generating a single video frame.
2. The color of all rectangles drawn within the same project must come from a rectangle palette with the following restrictions :
   1. The rectangle palette can only contain 4 colors.
   2. The rectangle palette must only contain fully opaque colors.
3. Rectangle position and dimensions must be aligned to canvas pixels (integers).

There is no size restriction for rectangles.

Rectangles are the primary resource to build large and/or simple shapes, though much less suited than sprites for drawing smaller, more intricate details.

### Sprite

Displays a small image on screen.

1. There cannot be more than 8 instances of sprites drawn upon generating a single video frame.
2. Each sprite is a rectangular image that can contain pixels of any color, unrestricted by the rectangle palette, to be drawn on screen.
3. Each pixel of a sprite must be either fully opaque or fully transparent.
3. The maximum dimensions allowed for a sprite are 32 pixels wide and 32 pixels tall.
4. Sprite position and dimensions must be aligned to canvas pixels (integers).

Sprites are a powerful way to draw small complicated shapes of various colors. Their scarcity and small size make sprites less suited than rectangles for dressing larger areas on the canvas.

### Common restrictions

1. Each object must be fully rendered at once (an object cannot be drawn halfway through the process of drawing another object).
2. Object of both types can be drawn on the canvas in any order.

Effect interpolation modes (from `Services/EffectParameterEvaluator.cs`) :
```C#
/// <summary>
/// Applies an interpolation mode to a progress value between 0 and 1.
/// </summary>
private static double ApplyInterpolation(
    double progress,
    EffectInterpolationMode interpolation)
{
    switch (interpolation)
    {
        case EffectInterpolationMode.Hold:
            return 0.0;

        case EffectInterpolationMode.Linear:
            return progress;

        case EffectInterpolationMode.EaseIn:
            return progress * progress;

        case EffectInterpolationMode.EaseOut:
            return 1.0 - Math.Pow(1.0 - progress, 2.0);

        case EffectInterpolationMode.EaseInOut:
            if (progress < 0.5)
            {
                return 2.0 * progress * progress;
            }

            return 1.0
                - Math.Pow(-2.0 * progress + 2.0, 2.0) / 2.0;

        default:
            throw new ArgumentOutOfRangeException(
                nameof(interpolation),
                interpolation,
                "Unsupported interpolation mode."
            );
    }
}
```