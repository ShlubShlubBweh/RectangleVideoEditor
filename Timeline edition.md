# Clip / track types

## Clips

There are currently 2 types of clips :

### Audio clips

Audio clips are sources that outputs audio

### Effect clips

Effect clips are sources that produce Skare commands, destined to be treated as graphical operations.

## Tracks

There are currently 2 types of tracks :

1. Audio tracks : Can only host Audio clips.
2. Video tracks : Can only host Effect clips.


# Interaction

## Keybinds

- Ctrl + Delete : Delete the primary selected clip, if any.

## Clip interactions

Clips cannot have their start frame lower than zero.

### Edge grab

Grabbing and dragging a clip edge modifies the clip duration / start frame, so the grabbed edge follows the cursor, while the opposite edge stays at the same timeline position.

Clips cannot be resized smaller than 1 frame.
Edge dragging cannot move the clip to a different track.

Edge-resizing can only affect 1 clip at a time. Grabbing a clip edge will automatically deselect all other clips, even if shift is held down.

### Body grab

Grabbing and dragging a clip body modifies the clip start frame so the clip follows the cursor.

A clip can also be body-dragged onto different tracks, so long as they can hold that clip.

The minimum allowed start frame for a clip is zero, which is enforced by body-dragging.
When dragging a group of clips, the program preserves the offset between clips, so any clip in the group whose start frame is zero will effectively prevent to drag the group further towards zero.

## Clip selection

Clips can be selected in 2 ways : normal selection and primary selection.

### Primary selection

Clicking or shift+clicking a clip **primary-selects** the clicked clip.
There can only be 0 or 1 primary-selected clip. Primary-selecting a new clip un-primary-selects the previously primary-selected clip, if any.

Primary selection is useful for operations that can only target 1 clip, even if multiple clips are normal-selected.

### Normal selection

Multiple clips can be normal-selected at the same time. Normal selection is useful for operations that can target multiple clips at once.

Primary-selected clips are also always normal-selected.

- Clicking a clip normal-selects it (it gets primary-selected too), while un-normal-selecting all other clips.
- Shift+clicking a clip normal-selects it (it gets primary-selected too), while preserving the normal-selection state of all other clips.
- Shift+clicking an already-normal-selected clip doesn't change the normal-selection state of any clip, but primary-selects the clicked clip.

Grabbing a clip edge will automatically deselect all other clips, even if shift is held down.

## Clip dragging

Clip dragging supports dragging multiple clips at once.

Group-dragging is currently handled in `MainWindow.axaml.cs`. It is designed like so :

1. When clicking a clip (`EffectClip_PointerPressed` and `AudioClip_PointerPressed`), **the program gathers all normal-selected clips** through `CaptureSelectedTimelineClips()` into the list `_draggedTimelineClips`, as a set of `TimelineClipDragItem` objects. These objects persist until the mouse button is released (`_draggedTimelineClips.Clear()`), and they store the original start frame and track index of the selected clips.
2. When moving the pointer (`TimelineClip_PointerMoved`) : 
   1. the program first resolves the destination of clips start frames (`MoveSelectedTimelineClipsHorizontally()`).
   2. Then, the program attempts to resolve track transfer for `_draggedTimelineClips`, through `MoveSelectedTimelineClipsBetweenTracks()`.

### Track transfer

Track transfer is done somewhat like so (in `MoveSelectedTimelineClipsBetweenTracks()`) :

1. During track transfer, dragged clips originally located on the same track will guaranteedly share their destination track.
Thus, all `_draggedTimelineClips` are first sorted into groups called "transfer plans", by their track index. The track transfer will only process the destination of each transfer plan instead of every clip one by one, and will only then resolve individual clips.
2. The original track index of the dragged clip is stored as `_draggedAnchorOriginalTrackIndex`, and the destination track is stored as `newAnchorTrackIndex`.
3. For each transfer plan :
   1. Store the offset between this plan's original track and `_draggedAnchorOriginalTrackIndex`, as `originalOffset`.
   2. Find the appropriate destination track index for this plan through the **track destination algorithm**.

#### The track destination algorithm

This algorithm is located in `FindGroupDestinationTrackIndex()`. It consists in a 4-steps check sequence to find the destination track of each transfer plan.

Each step of the algorithm represents a priority, see below.

__Shema Notation__
- `x` : An unchecked track
- `_` : A track checked in a previous step
- `0` : The first track checked during this step
- `🠈` / `🠊` : A track checked during this step, after `0`
- `|` : The `newAnchorTrackIndex` track

Consider that `originalOffset` is `+5`

| Step | Priority |
| --- | --- |
| 1 | Preserve the original offset (try `newAnchorTrackIndex + originalOffset`) |
|| `x x x x \| x x x x 0 x x x x` |
| 2 | Find a valid track between `newAnchorTrackIndex` and `newAnchorTrackIndex + originalOffset`, excluding `newAnchorTrackIndex`, itterating from the furthest to the closest to `newAnchorTrackIndex`. |
|| `x x x x \| 🠈 🠈 🠈 0 _ x x x x` |
| 3 | Find a valid track on the same side of `newAnchorTrackIndex` as `newAnchorTrackIndex + originalOffset`, itterating from closest to furthest of `newAnchorTrackIndex`, excluding `newAnchorTrackIndex` |
|| `x x x x \| _ _ _ _ _ 0 🠊 🠊 🠊` |
| 4 | Find a valid track on the opposite side of `newAnchorTrackIndex`, itterating from closest to furthest of `newAnchorTrackIndex`, including `newAnchorTrackIndex`. |
|| `🠈 🠈 🠈 🠈 0 _ _ _ _ _ _ _ _ _` |

This algorithm doesn't prevent multiple transfer plan to choose the same track.
My motivation for this is as follow (from _projet C# (73)_) :
> My take would be that the practicality here would be insignificant enough that I'd rather settle on the way that's the least complicated to implement, which I assume would be to allow clips from different tracks to collapse together.

Because `TimelineClipDragItem` objects hold the original start frame and track index of each dragged clip, changes performed through dragging won't persist until the dragging is over.
Have 3 clips on different tracks, select them all, drag them so they all appear on the same track, then drag the dragged clip back to its original track : The other clips will also appear back on their respective original track.

# Minimum/Maximum frame

Each timeline viewport (`TimelineViewport/TimelineViewportState.cs`) has a `MaximumTimelineFrame` property.

This property is primarily meant as an **indicator of the latest "meaningful" frame in the session**. It is useful for :
- deducing the scale that should be applied when fully zooming out.
- deducing how far the user should be able to scroll to the right.
- conveniently clamping the effective frame range of various actions (timeline cursor range, marker creation/movement range, etc.)

To calculate `MaximumTimelineFrame`, the program first uses a default value (`DefaultMaximumTimelineFrame` in the same class, currently `60`).
Then, in the active session, clip interactions such as create/resize/move/load project will calculate `clipStart + clipDuration` (this is the frame after the clip's last frame (its boundary)), and will pass this value to `RegisterClipEndFrame()` in `TimelineViewportState.cs`.
If the value is higher than the current `MaximumTimelineFrame`, then the later overrides the former.

`MaximumTimeline` is not project-persistent ; it resets then gets recalculated upon creating/loading a project.

---

The frame 0 is always considered as the minimum equivalent to `MaximumTimelineFrame`.

# Scaling / Scrolling

## Right margin

The timeline viewport has a margin value, stored as `MinimumZoomOutMarginPixels` in the `Timeline/TimelineSettings.cs` class.

Without a margin, when fully zooming out or fully scrolling to the right, the [`MaximumTimelineFrame`](#minimummaximum-frame) frame would touch the edge of the viewport. Having a clip end at `MaximumTimelineFrame` might cause visual ambiguity on whether the clip ends at the very edge of the viewport or continues further off-screen.

`MinimumZoomOutMarginPixels` adds a gap between `MaximumTimelineFrame` and the viewport edge, ensuring that no clip touches the right edge on full zoom out / scroll right, improving readability.

## Scaling

The timeline can be zoomed in and out by scrolling the mouse wheel while hovering the timeline clip viewport (including the ruler and marker lane).

Zooming up and down will offset the timeline viewport by following these priorities (from least to most prioritary)
- The timeline cursor (property `TimelineCursorFrame` of `Timeline/TimelineViewportState.cs`) must be centered in the viewport.
- The right of the viewport must be clamped to the first timeline frame.
- The left of the viewport (minus the [right margin](#right-margin)) must be clamped to the [`MaximumTimelineFrame`](#minimummaximum-frame).

The lowest possible pixels-per-frame scale (fully zoomed out) is calculated like so :
```cs
// In Timeline/TimelineViewportState.cs, FitTimelineToViewport() method.

PixelsPerFrame =
    (ViewportWidthPixels - TimelineSettings.MinimumZoomOutMarginPixels)
    / MaximumTimelineFrame;
```

## Scrolling

The timeline can be scrolled horizontally and vertically.

Vertical scrolling is clamped to not scroll further than the highest and lowest track.
Horizontal scrolling is clamped to not scroll further than the [minimum / maximum frames](#minimummaximum-frame).

# Markers

Markers are points that represent a frame in the timeline.

A marker is visually represented by the following set of visual elements :
- A marker head located in the Marker lane, at that marker's frame.
- A vertical line in the timeline clip workspace, at that marker's frame.
- The marker's name, located next to its head.

## Marker lane

The marker lane is located above the ruler.

## Interaction

### Adding a marker

To add a marker, double-click the **marker lane** (making sure to not click the head or name of another marker).
A new marker should appear at the nearest frame from the clicked position.

The frame of created markers is clamped within [minimum/maximum timeline frames](#minimummaximum-frame).

### Renaming a marker

There are 2 ways to rename a marker :
1. Double-click the marker name in the Marker lane.
2. Right-click the marker head ; in the dropdown menu, click "Rename".

### Moving a marker

To move a marker, click and drag the marker's head.

Marker movement is clamped within [minimum/maximum timeline frames](#minimummaximum-frame).

### Deleting a marker

To delete a marker, right-click the marker head ; in the dropdown menu, click "Delete".

## Marker number

Markers have a `MarkerNumber` property.
This is notably useful to differentiate markers by their default names (e.g. "Marker 1", "Marker 2", etc.).

Upon marker creation, this marker's `MarkerNumber` property is set to the lowest positive integer that no other marker has as their `MarkerNumber` value.

A deleted marker will free up its `MarkerNumber` value, which means `MarkerNumber` doesn't represent the creation order of markers.

# Other

