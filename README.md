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

Draws a rectangle on the canvas.

1. There cannot be more than 512 instances of rectangles drawn upon generating a single video frame.
2. A video project must have a single rectangle color palette with the following restrictions :
   1. The rectangle palette must contain exactly 4 colors.
   2. The rectangle palette must only contain fully opaque colors.
3. Each rectangle drawn within a project must be filled with one of the colors included in the rectangle color palette of this project.
4. Rectangle positions and dimensions must be aligned to canvas pixels (integers).

There is no size restriction for rectangles.

Rectangles are the primary resource to build large and/or simple shapes, though much less suited than sprites for drawing smaller, more intricate details.

### Sprite

Draws a small image on the canvas.

1. There cannot be more than 8 instances of sprites drawn upon generating a single video frame.
2. Each sprite is a rectangular image that can contain pixels of any color, unrestricted by the rectangle palette, to be drawn on screen.
3. Each pixel of a sprite must be either fully opaque or fully transparent.
3. The maximum dimensions allowed for a sprite are 32 pixels wide and 32 pixels tall.
4. Sprite positions and dimensions must be aligned to canvas pixels (integers).

Sprites are a powerful way to draw small intricate shapes of various colors. Their scarcity and small size make sprites less suited than rectangles for dressing larger areas on the canvas.

### Global restrictions

1. Each object must be fully rendered at once (an object cannot be drawn halfway through the process of drawing another object).
2. Object of both types can be drawn on the canvas in any order.