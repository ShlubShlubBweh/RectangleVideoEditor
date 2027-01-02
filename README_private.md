# TODO

From projet C# (51) :
> My current preferred idea would be to eventually make a Lua IDE (either within the video editor or as a different program) to ease the process of creating script packs.
Then, I could store effect script metadata within a Lua multi-line comment in the beginning of the effect script, in a C#-readable format, allowing to keep both metadata and code in the same file without having to run the file to access the metadata.
> 
> However, such custom IDE would be more of a QoL feature that I don't currently find prioritary (especially if we adjust how scripts work in the future).
Thus, for now, I'd opt for giving the metadata-extraction process access to the ScriptPack library-loading system, and keep in mind that we might change this later.

Effect metadata is currently retrieved by having the effect script return a Lua table ; thing is, this requires running the script, which might contain `skare.require()` calls.
Since we kept that approach for now, we decided to modify the program so dependencies are loaded during metadata retrieval (and then loaded later again for script execution), so no error arises from `skare.require()`.
We can eventually simplify back this system once we switch to Lua-comment-based metadata.

---

Currently for parameters, only the parameter itself has a description, not its fields.
Might update that, but ask ChatGPT first whether it would be worth.

---

Screen clear using a single screen-wide rectangle (required, would dig in the rectangle budget)

---

If I require effect parameters to specify a value type for each field, then I might wanna add a custom "rectanglePaletteColor" type for effect arguments.

---

When the clip UI and effect clip properties UI is more developped, add a symbol on effect clips to indicate when they're missing a required asset. Click on this symbol to open the effect's properties.

---

Implement vertical/horizontal flip for sprites.

# Remarks

(2026.12.10) Some rendered rectangles would appear +- 1 pixel too wide. This was due to Windows screen scaling being at 125%. Rectangles will appear pixel-perfect by setting Windows screen scaling to 100%.

---

(2026.12.12) ChatGPT is currently implementing the new Scriptpacks structure (projet C# (11)). One detail : When a script pack misses a metadata entry, the debug still shows an interpretation of this entry value. E.g. "Name:", "Version:", "ID: 00000000-0000-0000-0000-000000000000" (debug then specifies which fields are invalid).

---

Semantic versioning - Dependency range syntax : 
> - 1.2.3: exactly version 1.2.3.
> - \>=1.2.3: version 1.2.3 or newer.
> - \>=1.2.3 <2.0.0: version 1.2.3 or newer, but below 2.0.0.
> - \>=1.0.0 <3.0.0: any compatible version within that range.
>
The editor uses SemVer 3.0.0, which supports a more complicated syntax. See "projet C# (12)" for details.
ChatGPT deliberately chose to restrict the syntax for script packs dependency range, which I currently agree with for simplicity, but might change that later if the `metadata.json` of script packs gets generated automatically.

If there are two comparisons, they must form a lower bound followed by an upper bound (dictated in `/Validation/DependancyVersionRangeParser.cs`)
E.g. `<=1.2.3 >1.0.0` is invalid.
Sounds nitpicky, but I'm niew to versioning and I assume it's good practice to always start with a lower bound, so I'd leave this restriction on.

Additionally :

- The maximum range length is limited to 2048 characters.
- Each version inside the range must be a valid strict SemVer version.
- The Semver library handles the actual comparisons and prerelease rules.
- A range such as >=2.0.0 <1.0.0 is syntactically valid, but cannot match any installed version. We'll handle that as an unsatisfied dependency during resolution.
> 

---

Script pack dependencies scenarios :
- Pack has no dependencies:	Valid
- Required pack is installed at a compatible version:	Valid
- Required pack is missing:	Invalid
- Installed versions are incompatible	Invalid
- Several compatible versions exist:	Highest version selected
- Two packs depend on each other:	Both invalid
- Three packs form a dependency cycle	All three: invalid
- A depends on B, and B has a missing dependency:	Both invalid
- A depends on B, and B depends on C:	A only exposes B, not C
- Highest compatible version has broken dependencies:	Dependent pack invalid; no fallback (even if there is a valid lower version that works. Questionnable, but I think it's right to point out broken packs like that instead of falling back). The error message currently doesn't specify whether a working valid pack of lower version is available, but I won't bother for now.

---

Ctrl+f "2. Understanding namespace conflicts"
(projet C# (13))
In script packs, a lua script cannot have the same name as a directory in the same folder, regardless of capitalization.
(e.g. `./Libraries/Fonts.lua` and `./Libraries/Fonts/Font3x5.lua` or `./Libraries/fOnTs/`)

This is because these paths are turned into a Lua table structure, which would produce a conflict at the field `skare.libraries.fonts`. ChatGPT says ignoring the case "_avoids differences between Windows and other operating systems_".

--- 

(Projet C#(13))
Ctrl+f("When it comes to Lua environment lifetime, I'd currently settle on having one environment per generated frame, to keep things simple.")

I settled with this for now, but might change it later on.

---

Error messages probably suck generally, but they do the job for now (currently at "projet C#(15)")

---

Current rendering pipeline as of projet C# (16) :
```
Lua effects + C# visual commands (sprites)
              |
              v
          FrameData
              |
              v
         FrameProcessor
              |
              v
        ProcessedFrame
              |
              v
       RectangleRenderer
```

---

If needing in-depth explanation of core functionalities, check "projet C#(16)" and "projet C#(17)" ; they contain a code review of everything done up to that point (the latest addition being the Script pack functionality)

---

(Currently at "projet C# (22)") : I only now thought that, since the Scriptpack feature doesn't use the standard Lua `require` keyword, I can't just put in there Lua libraries with multiple files that use `require` and weren't designed with skare in mind.

I think it's fine. I wanted to use Lua scripts as an easy way for users to create intricate behaviors, even with little programming skills.
With the Scriptpack system, the user simply has to import a valid script pack into the project's Scriptpack folder. Scriptpack A can then use Scriptpack B by simply adding B's Id to a Lua alias in A's dependencies, then any script in Scriptpack A can use any library of Scriptpack B by simply calling `skare.require(scriptpack_b_alias.lib_path)`.
I think the unusability of `require` is a fair tradeoff for such feature. Skare scripts shouldn't require very complicated code anyways, unless I literally turn the editor in a game engine, which I don't plan currently.

---

(Currently at "projet C#(25)") : I currently settled on only having 2 types of timeline tracks : Video and Audio.
This implies that clips in a single Video track could render rectangles and sprites, instead of splitting these tasks into 2 distinct track types.

I currently settle on this design because I'm still unsure of whether and how Lua scripts could interact with sprites (I remember telling ChatGPT that this should not happen a while ago, but I'm now considering it).
I think it would be welcome to profit of the flexibility of Lua scripts to help rendering sprites.
But we're still currently building the timeline/tracks implementation, so I think this should wait, and that the current architecture should be rather friendly with introducing script-sprite interactions later on.

--- 

(Currently at "project C#(31)")
When importing audio files, 2 files with the same file name will be considered duplicates (even if their content aren't). Probably gonna adjust that.

---

(projet C#(37))
Settled on the design to have Lua scripts handle images and animations.

---

From "projet C#(42)" :

About image caches :
- Decoded images are cached.
- Cropped regions are cached.
- Each image has a maximum of 256 cached crops.
- Old crops are evicted using FIFO.
- Cache cleanup can be triggered when assets are removed.

---

From "projet C#(43)"

For JSON arrays, we settled on the following :
- JSON objects become Lua tables with string keys.
- JSON arrays become Lua tables with numeric indices, with a small marker in their metatable identifying them as arrays. This also preserves empty arrays.
- JSON null becomes a special sentinel, accessible as skare.jsonNull (turning it into a `nil` Lua field would be ambiguous, and cause table iteration issues).

Additionally, JSON arrays will be assigned a metatable containing the field `.__jsonArray = true`. This metatable is currently stored under `skare.__jsonArrayMetatable`.
That allows to identify Json metatable through `getmetatable(heroWalk.metadata.frames).__jsonArray`.

--- 

From "projet C#(43)"

When a Lua effect script requires an asset of type "image", it gets passed the following table :
```lua
--[[
@field image  A value that represents the source image.
@field width  The width of the source image.
@field height  The height of the source image.
]]
```
And for a request of type "animation" :
```lua
--[[
@field image  A value that represents the source image.
@field width  The width of the source image.
@field height  The height of the source image.
@field metadata  The metadata of the animation (for aseprite, this is the parsed content of the JSON file).
]]
```

To draw a sprite through a Lua effect, in the returned table of `skare.draw`, add such table :
```lua
--[[
@field skaretype  The type of skare object to draw ; "rectangle" or "sprite".
@field source  The source image (found in the .image field of image/animation tables obtained as assets arguments).
@field x  The X position where to draw the sprite on screen.
@field y  The Y position where to draw the sprite on screen.
@field sourceX  In the source image, the topmost position of the rectangular area to draw into the resulting sprite.
@field sourceX  In the source image, the leftmost position of the rectangular area to draw into the resulting sprite.
@field width  In the source image, the width of the rectangular area to draw into the resulting sprite (capped to 32, cannot be less than 0).
@field height  In the source image, the height of the rectangular area to draw into the resulting sprite (capped to 32, cannot be less than 0).
@field rotation  The rotation to apply to apply to the resulting sprite (degrees = math.floor(n) * 90).
@field originX  The X offset of the pivot for sprite rotation, relatively to the top left corner of the unrotated sprite.
@field originY  The Y offset of the pivot for sprite rotation, relatively to the top left corner of the unrotated sprite.
]]
```

---

From "projet C# (44)"

Because the whole Aseprite metadata is written for that its frame array starts from `0`, I chose to make the Lua table of frames also starts from `0` (instead of the conventional `1` for Lua arrays).
This goes against Lua array convention, and isn't directly compatible with `ipairs` and `#`, but I think it's less of a drawback than to have to  `+ 1` everything when referring to the aseprite metadata to seek the right frame.

ChatGPT suggested that only the aseprite `.frames` array should be zero-based, and that other arrays should still be one-based. It suggested to explicitate this gimmick in the documentation.

---

From "projet C# (53)"

> an Initial ["Initial"-typed parameter of an effect script] field without a declared default is still included in InitialValues, with a C# null value. This represents Lua nil when we eventually pass it to Lua.

Basically, when declaring the following parameter :
```lua
color = {
    displayName = "Color",
    type = "initial",

    fields = {
        value = {
            default = 3
        },

        visible = {}
    }
}
```
The C# initial values would ressemble :
```C#
new EffectParameterInstance
{
    InitialValues = new Dictionary<string, object?>
    {
        ["value"] = 3.0,
        ["visible"] = null
    }
};
```
When passed to Lua, this `null` becomes `nil`.
So, while the `"visible"` entry would exist in C#, there'll be no trace of it in the resulting Lua table.

This was done on purpose ; while Lua can't know if the initial value was either `null` or missing, I found this less of a drawback than translating this `null` into Lua `skare.nilValue`, which would incrase the complexity on the Lua side.

---

(projet C# (54))
About effect parameters, as hardcoded in `/Scripting/LuaFrameGenerator.cs`, keyframe interpolation methods are passed to Lua under the following names :
`"hold"`, `"linear"`, `"easeIn"`, `"easeOut"`, and `"easeInOut"`.

---

(projet C# (55))

The current effect script parameter pipeline :
1. `TimelineFrameGenerator` evaluates each parameter for the current effect frame.
2. `EffectParameterEvaluator` calculates the current state, interpolation, and time since the last keyframe.
3. `LuaFrameGenerator` converts that information into Lua tables containing .state, .timeSinceKeyframe, and .keyFrames.
4. Initial parameters receive an empty keyFrames table, while Event and Gradual parameters receive their authored keyframes.

---

In effect scripts, asset type can only be `"image"` or `"animation"`, but not both.
I thought of adding the possibility to allow multiple asset types for one slot.
For now, I disagree, because I like the certainty and simplicity of one-type-only.

I find this restraining in the case where a script would somehow need to accept both types in a single, required slot.
Implementing a system of "requiring either of XY... slots", each slot allowing a different type, would be more tedious than multi-type slots.

However, since asset slots currently only support images and animations, if the user wants a required slot to accept both, then they might as well use an animation-typed asset slot, and turn any image they want into 1-frame animations.
I find that kinda janky, but reasonable in this tense context.

---

projet C# (91)
We just added `/Services/AutomaticHitboxSizer.cs`. In the section `// Round outward to ensure the body fully contains the drawing bounds.`, visual width/height might vary by 1 px depending on the hitbox origin offset. Verify that once the pipeline is implemented.

Also `Processing/TimelineFrameGenerator.cs` calculates each effect's hitbox every frame. I find it relevant for "Fixed" and "Resizable" hitbox due to their clipping.
However, "Automatic" has no clipping, so I only find it relevant for display, in which case it's only useful when an effect is selected, so so far, I see no need to calculate "Automatic"-sized hitbox bodies.
I let that be for now because I find more intuitive to calculate "Automatic"-sized hitboxes the same way as other sizing types, but if I need better performances, this will be an area of improvement.

# Feelings

- (2026.12.12) I don't think rewriting ChatGPT code by hand is that useful, since it doesn't seem to help much at improving my ability to generate code myself.
I've switched to copy-pasting ChatGPT code when available, though still review the code before proceeding.

---

Currently at "projet C# (55)", 2026.12.21. Across development, I'd sometimes give ChatGPT examples to illustrate and justify the features I want.

ChatGPT would usually keep these examples in mind, and would tend to try to realize them as soon as the infrastructure would allow it.
Sometimes, it's not that bad : ChatGPT would focus on non-prioritary elements just because they were part of a prior example.
Other times, worse, ChatGPT would take decisions that would go against the global project philosophy, for the sake of fidelity to a prior example.

Examples :

- In "projet C# (52)" - CTRL+F : "_Blink.duration would decide of the amount of milliseconds to keep that blink active_", about effect parameters of Event/Gradual types, I proposed to let Lua scripts `skare.draw()` know the time since the last passed keyframe.
I the following example : An effect could have a "blink" parameter, and having a keyframe of value "300" would allow `skare.draw()` to make the character blink for the `300`ms following this keyframe.
In "projet C# (54)", CTRL+F : "_Step 1 — Create EvaluatedEffectParameter.cs_", ChatGPT introduced the effect property `public double? TimeSinceKeyframeMilliseconds { get; set; }` to the `EvaluatedEffectParameter` class. Yet, we had always used the `second` as time unit, so I'm certain that ChatGPT used `millisecond` instead to stay in line with my original example (ChatGPT never argued about which unit we should use for `TimeSinceKeyframe`. The only other time I remember us handling milliseconds was with Aseprite JSON data, which uses ms by default).
I told ChatGPT to use `seconds` instead of `ms` as a standard.

- When we were setting up Aseprite animation compatibility ("projet C# (45)"), once we finished implementing the pipeline of passing animation data to Lua `skare.draw()`, ChatGPT went on to implement helper functions for Lua scripts to handle the received data.
They told me to implement Lua code to turn a frame index into the right data to draw this frame, then a function to query a frame tag, then a function to get a frame index at a certain time, for a certain tag, handling pingpong and forward mode.
Afterwards, at "projet C# (46)", CTRL+F : "_Step 1 — Add reverse playback support_", ChatGPT told me to add Lua-sided reverse playback support, at which point it seemed obvious that ChatGPT was trying to build a fully-fledged Lua-sided Aseprite data handling ecosystem.
While such ecosystem is welcome, its present priority was low, because Lua scripts are fundamentally video project assets, and until the software is shippable, Lua scripts only serve to test whether the editor is working correctly. Thus, I told ChatGPT to stop developping Lua-sided animation handling, and go back to the editor.

---

projet C# (92)
CTRL+F "_The first step is to establish a single, reusable mathematical transformation that both rectangle and sprite commands can eventually use._"
ChatGPT told me the mathematical operations that should be set up in `Services/HitboxTransformService.cs`.

Even though it would've been simple to figure out how to implement these operations, I rather asked ChatGPT to produce what should be the full content `Services/HitboxTransformService.cs`.
Very lazy, though it just saves so much time to let ChatGPT do it, especially since this was a minor component that didn't require fine observing.

At this point, whatever effort I put in the project is either to ensure that ChatGPT doesn't deviate from my plan, or to test implementations as ChatGPT tells me to.


# ChatGPT pros

## projet C# (5)

Ctrl+f "I agree with your roadmap order. Here are the requested files."
(2026.10.12)

The "sprite" feature (see the referred message) was planned from start, but decided to keep it secret until now so we would first fully focus on the rectangles rendering part.
**Real developpers would definitely kick me out for doing that kind of thing, but ChatGPT simply agreed**.

Looking back, I think ChatGPT would've been able to keep things simple if it had both rectangles and sprites features in mind from start.
Only bringing up sprites at this point wasn't the best when it came to naming things too, as ChatGPT didn't anticipate to have to differentiate rectangle processing from sprites processing. I don't think it's that bad at this point, but it still could've been avoided.

## projet C# (5)

Ctrl+f "I don't want to give you replacement code based on older copies of those files."

ChatGPT seems cautious about version control overall. It asked me a couple times so far to send back my current code to ensure that it's up to date.
(Good for me ; I've always neglected version control shenanigans and still miss solid habits about that)


# ChatGPT cons

A collection of poor choices from ChatGPT

I have used the free ChatGPT plan, where I'm eventually forbidden to interact more with a given context window, and have to create a new window with a summary of the old one.
Paid plans would likely provide better results.

## project C#(4)

Ctrl+f : _idk, find out_
(2026.10.12)

Lua scripts are the main way of telling the software to render rectangles on screen.
This feature is meant to make it easy for users to implement custom logic.

To illustrate the principle of Lua scripts depending on each other, I gave ChatGPT the example of a script A that turns a string input into a set of rectangles shaped like this string, and a Script B that would draw a text box, and draw text inside using script A :

From "projet C# (1)" :
> For example, script A takes a string and returns a set of rectangles that visually mimic the string, and script B draws a textbox, with text inside, generated through script A

ChatGPT understood this dependency concept, but **started comitting a lot of effort towards implementing the specific text-handling scripts from this example, while it wasn't the primary goal.**
Lua scripts are project assets ; they need to be supported early on, but making fully-fledged scripts is like creating assets for a video project, which was a very low priority here (we had just finishing implementing Lua script handling, and all the Lua scripts were still stashed in `MainWindow.axaml.cs`)

This shows that ChatGPT might take a direction good at its core, but bad in my own vision of the project.
Hence the importance of prompting properly.

## projet C# (4)

Ctrl+f : "Before proceeding : in the rectangle optimization of the TextTools script, I thought it could be worth allowing optimized rectangles to overlap each other."
(2026.10.12)

ChatGPT was working on a method to return a set of rectangles that would mimic the shape of a string input.
ChatGPT first settled on storing each font character as a bitmap, then optimize this bitmap into rectangles every time the character has to be drawn.

**Why this was a poor choice** :
- Characters could instead be stored as a set of rectangles in a lua table. E.g. ```
[h] = {
    {0, 0, 1, 7}, -- x, y, width, height
	{4, 0, 1, 7},
	{0, 3, 7, 1},
}```
- This format supports scaling just like bitmaps
- Already optimized and ready for use
- Overall simpler design

---

Ctrl+f : "Step 34 — Add the characters a, b and c"
(2026.10.12)

ChatGPT proposed a few characters made out of as few rectangles as possible (overlapping possible).
We previously settled on how to make a clean "h". However, here's how he generated for the characters "a", "b" and "c" :

<img src="README_assets/Screenshot 2026-12-10 165140.png" width = "200"/>
_A render of the string "abch"_

This is ugly.
ChatGPT was good at generating bitmaps for each character, but struggled to generate characters with the above restrictions.

## projet C# (6)

(2026.10.12)

As I reached this step, I know the program structure, how things work, which thing does what (I mostly rewrite ChatGPT suggestions by hand rather than copy-pasting so I understand as I write ; I sometimes use copy-paste for redundant code or when I'm confident that I understand the thing already. For lua scripts, which I'm fluent in, I'd often copy-paste and proofread before/after doing so).
I also feel competent in supervising ChatGPT. So far, I've always been rather quick to catch ChatGPT's bad behaviors.

Following and observing ChatGPT's workflow feels instructive.
Everything looks easy and I understand everything, which is especially satisfying considering how easy it is to screw up into spaghetti code, when I dev by myself.
I'm always confident that whatever I want for this project, ChatGPT will be able to lead me there.

However, **I feel that my ability to generate C# code is still much lacking**.
I feel like I must think of the code by myself in order to be fluent in C#. Though, I still sorta remember ChatGPT's "good" practices.

Finally, I keep in mind **the risk of suddenly losing access to ChatGPT**. Internet failure, future AI restrictions, etc.
Seeing that chats windows are restricted but can carry their context in new windoows (currently in my 6th chat window), I assume that I'll be able to keep using ChatGPT for a while, but I'll be satisfied when I'll reach a point where I can part with it.
Also I have no idea how much energy I'm burning by doing this. One more reason to not stick with ChatGPT.

--- 

Ctrl+f : "Excellent. Next, we'll update Processing/FrameProcessor.cs."
(2026.10.12)

In previous AI-generated code, ChatGPT told me to write : 
```
if (sourceFrame == null)
    throw new ArgumentNullException(nameof(sourceFrame));
```

In this updated code, ChatGPT replaced that snippet by :
```
ArgumentNullException.ThrowIfNull(sourceFrame);
```

Looks like the older ChatGPT settled on the `if` method without being aware of `.ThrowIfNull`.
That's insignificant here, but such phenomenon could be troublesome in more intricate designs.

---

Ctrl+f : "One detail : in ValidateSprite, the sprite minimum / maximum widths are hardcoded in the if statement"
(2026.10.12)

In the previous ChatGPT message, to validate the sprite dimensions in the `FrameProcessor` class (applies optimization / effects on raw frames), ChatGPT hardcoded the sprite dimensions limit in an `if` statement like so :
```
if (sprite.Width < 1 || sprite.Width > 32 ||
    sprite.Height < 1 || sprite.Height > 32)
```

This is not good, as these numbers should be centralized, which is the purpose of the `ProjectValidator` class.
Yet, earlier in that same code, ChatGPT correctly used `ProjectValidator` to validate rectangles dimensions, like so :
```
if (rectangle.Width < ProjectValidator.MinimumRectangleWidth ||
    rectangle.Height < ProjectValidator.MinimumRectangleHeight)
```

`.MinimumRectangleWidth|Height` was already inplemented in `ProjectValidator`, while sprite dimensions limits were not.
Still, I think this is critical enough that ChatGPT should've suggested to centralize sprite dimensions limits, which it didn't.

In fact, I had the same issue with palette restrictions : The program's rectangle palette is limited to `4` colors, yet ChatGPT had hardcoded this `4` in an isolated `if` statement, just like it did above with `sprite.Width|Height`.
Here as well, I was the one who manually added `ProjectValidator.RequiredPaletteColorsLenght` to centralize this restriction value.

Though, after I pointed out this bad habit, ChatGPT took upon itself to add `ProjectValidator.MaximumSpritesPerFrame` to centralize the maximum amount of sprites allowed in a frame.

---

While ChatGPT is usually supportive of centralizing values that are intended to be the same at different places in the code, ChatGPT seems to commonly not think about centralization.

My biggest example : during the implementation of UI elements for effect clips in `MainWindow.axaml`, we had already long settled that colors should be centralized in `app.axaml`.
We had already established the color of audio clips and centralized it.

Then, in "projet C# (49)", ChatGPT told me to add this to `MainWindow.axaml` in order to render effect clips :
```xml
<Grid>

    <!-- Audio clips -->
    <ItemsControl ItemsSource="{Binding AudioClips}">

        <ItemsControl.ItemsPanel>
            <ItemsPanelTemplate>
                <Canvas ClipToBounds="True"/>
            </ItemsPanelTemplate>
        </ItemsControl.ItemsPanel>

        <ItemsControl.Styles>
            <Style Selector="ContentPresenter"
                   x:DataType="viewModels:TimelineAudioClipViewModel">
                <Setter Property="Canvas.Left"
                        Value="{Binding Left}"/>
            </Style>
        </ItemsControl.Styles>

        <ItemsControl.ItemTemplate>
            <DataTemplate x:DataType="viewModels:TimelineAudioClipViewModel">

                <Border Width="{Binding Width}"
                        Height="22"
                        Margin="0,3"
                        CornerRadius="3"
                        Background="{StaticResource AudioClipBackgroundBrush}">

                    <TextBlock Text="{Binding DisplayText}"
                               Foreground="White"
                               VerticalAlignment="Center"
                               HorizontalAlignment="Center"/>

                </Border>

            </DataTemplate>
        </ItemsControl.ItemTemplate>

    </ItemsControl>

    <!-- Timeline effects -->
    <ItemsControl ItemsSource="{Binding Effects}">

        <ItemsControl.ItemsPanel>
            <ItemsPanelTemplate>
                <Canvas ClipToBounds="True"/>
            </ItemsPanelTemplate>
        </ItemsControl.ItemsPanel>

        <ItemsControl.Styles>
            <Style Selector="ContentPresenter"
                   x:DataType="viewModels:TimelineEffectViewModel">
                <Setter Property="Canvas.Left"
                        Value="{Binding Left}"/>
            </Style>
        </ItemsControl.Styles>

        <ItemsControl.ItemTemplate>
            <DataTemplate x:DataType="viewModels:TimelineEffectViewModel">

                <Border Width="{Binding Width}"
                        Height="22"
                        Margin="0,3"
                        CornerRadius="3"
                        Background="#FF7655A6">

                    <TextBlock Text="{Binding DisplayText}"
                               Foreground="White"
                               VerticalAlignment="Center"
                               HorizontalAlignment="Center"/>

                </Border>

            </DataTemplate>
        </ItemsControl.ItemTemplate>

    </ItemsControl>

</Grid>
```
This is the part that renders audio and effect clips.
Notice that in the `Audio clips` section -> `ItemsControl.ItemTemplate` block, the border's `Background` is rightfully centralized.
This snippet was already in `MainWindow.axaml` a while before ChatGPT gave me this code (it was like "replace this whole section by that").

Meanwhile, in the `Timeline effects` section -> `ItemsControl.ItemTemplat` block (part of the newly-generated code), the exact same `Background` field contains a hardcoded color.

I guess a more premium ChatGPT version would've kept in mind that I wanted to centralize that kind of stuff, but this snippet shows a clear tendency to skip centralization in the free ChatGPT version (~2026.12.20).

---

"projet C# (64)", ctrl+f "_there is no converter for Avalonia.Media.Color_".

In the process of debugging the save/load pipeline, ChatGPT pointed out that, for the rectangle palette -which uses Avalonia colors from `Avalonia.Media.Color`- had JSON serialization break its color values.
ChatGPT then immediately produced a protocol to make Avalonia colors compatible with JSON serialization.

However, we had originally settled on using Avalonia colors in project palette to keep things simple while developping the app.
Ultimately, users should be able to color-pick each color in the palette.
ChatGPT didn't account for that (understandably, it's pretty far in the project scope), and immediately attempted to adjust the system for Avalonia colors without considering that this color format was to be changed eventually.

---

"projet C# (75)", ctrl+f "_Test 10 — Mixed selection with fallback destination resolution._"

We were testing dragging a set of selected clips, specifically the 4-steps algorithm that handles track transfer for clip groups.
In test 10, ChatGPT produced wrong expected results (notably expected an audio clip to end up on a video track). I pointed it out, and ChatGPT produced new expectations that still contained an error.

Right after test 10 (I ended up making my own test setup rather than letting ChatGPT do it), we proceeded to a new test for the 4th step of the algorithm.
So, ChatGPT produced a test, then later in the same message as this test, said that this very test was flawed, as not properly testing the 4th step of the algorithm (ctrl + F "_I caught a flaw in this test before asking you to run it: the proposed arrangement doesn't actually exercise Step 4_").
I asked ChatGPT to produce a correct test, and the exact same thing happened again.

Overall in these tests, ChatGPT was doing fine with tests that only contained 1 to 3 clips. The mistakes only happened in 4-clips tests.