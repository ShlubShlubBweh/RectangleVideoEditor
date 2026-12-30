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

To add a marker, double-click the **marker lane**, making sure to not click a marker head or a 

### Renaming a marker

### Moving a marker

### Deleting a marker


# Other

---

About clip scaling (projet C# (78)) :
> MaximumTimelineFrame must represent the furthest frame boundary, not the index of the last frame. For example, a clip occupying frames 0 through 59 has its ending boundary at frame 60.

`Timeline.MinimumZoomOutMarginPixels` `MinimumZoomOutMarginPixels`
`Timeline.TimelineViewportState` `MaximumTimelineFrame`

---

Markers, Marker lane

---

Marker number instead of creation order