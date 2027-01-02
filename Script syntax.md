# Globals

## `skare`

A table that contains global services for any script.

### `.jsonNull`

A special value used to illustrate JSON `null` values in Lua tables built from JSON.

### `skare.__jsonArrayMetatable`

A table whose reserved use is to be bound as a metatable to JSON arrays, allowing to differentiate them with Lua tables built from JSON objects.

### `skare.draw()`

A function to draw objects on screen, with the following arguments :
- [elapsedSeconds](#elapsedseconds) : Seconds elapsed since the first frame of the effect.
- [parameters](#parameters) : Parameters whose content is dictated by the metadata parameters field.
- [assets](#assets) : The contents of filled asset slots.
- [context](#context) : Project-wide data (FPS, canvas dimensions, etc.)

#### Arguments

##### `elapsedSeconds`

A number indicating the time -in seconds- elapsed between the first frame of this effect and the current frame.

##### `parameters`

##### `assets`

##### `context`


#### Return

`skare.draw()` must return a Lua table containing zero or more of the following objects :

##### Rectangle object

A lua table containing the following fields :
- `.skareType` : The object type. For rectangles, must be `"rectangle"`. `nil` is also interpreted as the rectangle type, but consider using it a bad practice.
- `.x` : Number, the x position where the rectangle should be drawn. Before rendering, this number is rounded through C# `MidpointRounding.AwayFromZero` : `1.49`->`1`, `1.5`->`2`, `-1.49`->`-1`, `-1.5`->`-2`.
- `.y` : Number, the y position where the rectangle should be drawn. Rounded the same way as `x`.
- `.width` : Number, must be greater or equal than 1. Rounded the same way as `x`.
- `.height` : Number, must be greater or equal than 1. Rounded the same way as `x`.
- `.colorIndex` : Number, a valid color index in the rectangle color palette. Must be an integer between `1` (first color) and `amount_of_palette_colors` (last color).

##### Sprite object

A lua table containing the following fields :
- `.skareType` : The object type. For sprites, must be `"sprite"`.
- `.source` : The source image. Source images are provided through [asset slots](#assetslots), whose data get passed to `skare.draw()` through the `assets` argument. The source image of an asset is located under `assets[sourceIndex].image`, for both single images and animations.
- `.x` : Number, the x position where the rectangle should be drawn. Before rendering, this number is rounded through C# `MidpointRounding.AwayFromZero` : `1.49`->`1`, `1.5`->`2`, `-1.49`->`-1`, `-1.5`->`-2`.
- `.y` : Number, the y position where the rectangle should be drawn. Rounded the same way as `x`.
- `.sourceX` : Number, the x position of the top left of the rectangular area that will contain the part of the source image to draw in a sprite. Rounded the same way as `x`.
- `.sourceY` : Number, the y position of the top left of the rectangular area that will contain the part of the source image to draw in a sprite. Rounded the same way as `x`.
- `.width` : Number, the width of the rectangular area that will contain the part of the source image to draw in a sprite. Must be greater or equal than 1. Rounded the same way as `x`.
- `.height` : Number, the height of the rectangular area that will contain the part of the source image to draw in a sprite. Must be greater or equal than 1. Rounded the same way as `x`.
- `.originX` : Number, the x position of the pivot point used for rotating the sprite. Can be decimal.
- `.originY` : Number, the y position of the pivot point used for rotating the sprite. Can be decimal.
- `.rotation` : Number, the rotation of the sprite ; can only represent 0°, 90°, 180° or 270°. This value is rounded, then multiplied by 90 to find the rotation in degrees, by this exact formula : `degrees = [ ((Math.Floor(number) % 4) + 4) % 4 ] * 90`.

# Effect metadata

Effect scripts must return a valid metadata, defining things such as what should be passed to this effect's `skare.draw()`.

# `.apiVersion`

The version of the metadata-handling system that this metadata was written for.

# `.assetSlots`

A table that defines what assets will be passed to `skare.draw()`. It contains a list of asset slot objects.

## Asset slot

A table that contains information about a single asset that the editor is expected to provide.
The index of this slot within the `.assetsSlots` table represents this slot's alias. If the asset slot is filled, its data will be passed to `skare.draw()` through the `assets` argument, at the location `assets[slot_alias]`.

Asset slot fields :
- `.displayName` : Non-empty string, the display name of the asset slot (notably used in visual interfaces).
- `.assetType` : The allowed asset type. Must be either `"image"` for [images](#image), or `"animation"` for [animations](#animation) (migth wanna make it more flexible).
- `.required` : Boolean, whether the `skare.draw()` of this effect cannot be called if this asset slot is empty.

# Project assets

Assets that the editor can pass to `skare.draw()`. Effects must declare [asset slots](#asset-slot) in order to get passed assets from the editor.
Once an asset slot is filled, `skare.draw` can access its data through the `assets` argument, under `assets[slot_path]`.

Lua cannot modify source assets directly (e.g. pixel modifications) ; this task is reserved to the C# part.

## Asset types

Assets come in the following types :

### Image

A table that represents a single image. The table has the following fields :
- `.image` : A Guid that represents the source image. Used to identify a source image when ordering to draw [sprites](#sprite-object).
- `.width` : The width of the source image.
- `.height` : The height of the source image.

### Animation

A table that represents an animation.
Animations currently support Aseprite format : They are made of one atlas image and one JSON metadata file.

An animation has the following fields :
- `.image` : A Guid that represents the source atlas image. Used to identify a source image when ordering to draw [sprites](#sprite-object).
- `.width` : The width of the source image.
- `.height` : The height of the source image.
- `.metadata` : Contains the parsed JSON metadata of the animation, in the same hierarchy. See [details](#details-on-animation-metadata).

#### Details on animation metadata

Any Lua table generated from a JSON array gets the metatable `{__jsonArray = true}`. You can check whether a table was generated from a JSON array by running `getmetatable(heroWalk.metadata.frames).__jsonArray`.

JSON arrays are translated into Lua arrays ; the later start from index `[1]`.
One exception : **the Aseprite `metadata.frames` Lua array starts from zero**. It is still given the metatable `{__jsonArray = true}`.
This is because several fields of Aseprite metadata refer to the `frames` table as a zero-based array ; I found less annoying to make a zero-array Lua exception than to force scripters to convert array indexes every time they use animation metadata.




----

skare.nilValue

From projet C# (52) : 
```lua
parameters = {
    color = {
        displayName = "Color",
        description = "The rectangle's palette color.",
        type = "initial",

        fields = {
            value = {
                default = 0
            }
        }
    }
}
```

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

---

projet C# (55) - CTRL+F "_Step 3 — Verify the parameters from Lua_" :
ChatGPT gave a bunch of lines to ensure that parameters are passed correctly.
For float values, rather than `value == number`, ChatGPT would use the format `math.abs(value - number) < 0.000001`, because of floating point stuff. ChatGPT would still use `value == number` for data that's guaranteed to be integer, such as keyframe positions.
Might wanna keep that in mind.

---

For details on scripts parameters, check "projet C# (55)", from the very top.

---

**`skare.draw()` `parameters` argument**

- `parameters[parameter].state` : A table that contains the value of each field of this parameter.
  - `state[field]` : The value of this field in the current active frame.

- `parameters[parameter].timeSinceKeyframe` : Time elapsed since the most recent keyframe, in seconds. `nil` if there are no recent keyframes.

- `parameters[parameter].keyFrames` : Only for Event and Gradual parameters.
    - `keyFrames[frameId].frame` : Frame number relative to the start of the parent effect (duration, not sorting index).
    - `keyFrames[frameId].state` : Complete parameter state at this keyframe.
    - `keyFrames[frameId].interpolation` : `"hold"`, `"linear"`, `"easeIn"`, `"easeOut"`, or `"easeInOut"`

---

**`skare.draw()` `context` argument**

The `context` argument provides project-wide information to the effect.

- `context.fps` : The project's frames per second.
- `context.canvasWidth` : The project's canvas width.
- `context.canvasHeight` : The project's canvas height.
- `context.currentFrame` : The current project frame number.
- `context.effectFrame` : The current frame number relative to the start of the effect.
- `context.colors` : A one-based array containing the project's rectangle palette.

Each entry in `context.colors` is a table containing three integer channels:
- `red` : Red channel, from 0 to 255.
- `green` : Green channel, from 0 to 255.
- `blue` : Blue channel, from 0 to 255.

For example:

```lua
local firstColor = context.colors[1]

print(firstColor.red)
print(firstColor.green)
print(firstColor.blue)
```

---

// Color indexes should be zero-based in C# internals, and
// one-based wherever the user deals with them (Lua scripts,
// display names, etc.)
Aseprite frames are still exceptionally zero-based, because the user might still want to interact with animation metadata.

---

- An effect is **invalid** if the effect script's metadata or code is malformed.
- An effect is **not ready** if it features empty asset slots (at the point of this check, the effect is necessarly valid)
- If any asset assigned to an effect cannot be loaded, this will lead to an **asset resolution error**.
- An effect is **valid and ready** when its .lua file content is not malformed, and all its required asset slots are filled with valid assets. Only then, the effect is eligible to rendering.


---

hitboxMetadata = {
        originX = 0,
        originY = 0,

        bodySizingMode = "automatic", -- "fixed", "resizable", "automatic"

        bodyOffsetX = 0,
        bodyOffsetY = 0,

        bodyWidth = 32, -- Nil when bodySizingMode is "automatic"
        bodyHeight = 32, -- Nil when bodySizingMode is "automatic"

        horizontalFlipEnabled = true,
        horizontalFlip = false,

        verticalFlipEnabled = true,
        verticalFlip = false,

        rotationEnabled = true,
        rotation = 0,

        clippingEnabled = true,
        clipToBody = false
    }

---

context.hitbox = {
        originX = 0,
        originY = 0,

        bodySizingMode = "automatic", -- "fixed", "resizable", "automatic"

        bodyOffsetX = 0,
        bodyOffsetY = 0,

        bodyWidth = 32, -- Nil when bodySizingMode is "automatic"
        bodyHeight = 32, -- Nil when bodySizingMode is "automatic"

        horizontalFlip = false,
        verticalFlip = false,
        rotation = 0,
        clipToBody = false
    }

---

Coordinates of drawing instructions remain treated as doubles by the C# part, to stay consistent with double hitbox origin coordinates, which are themselves meant to allow subpixel-precise rotation/flip/etc.

---

projet C# (95)
(on clippin sprites to hitbox body)
```
The processing will work like this:
1. TimelineFrameGenerator applies the hitbox transformation, as it already does.
2. FrameProcessor calculates the transformed sprite's output bounds and intersects them with the pixel-aligned hitbox body.
3. The processor records how many pixels must be removed from each edge.
4. SpriteRenderer applies those output-pixel crops after the sprite and hitbox transformations.
5. FrameRenderer adjusts the bitmap's top-left position to account for the removed pixels.
6. Completely clipped sprites are removed before the Skare sprite-count limit is checked.
```

> Completely invisible sprites will be removed before they reach the renderer.

Sprite processing order :
Sprite transformation -> Hitbox transformation -> Clipping