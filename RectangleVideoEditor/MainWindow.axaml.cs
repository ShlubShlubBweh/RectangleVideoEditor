using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Rendering;
using RectangleVideoEditor.Services.Audio;
using RectangleVideoEditor.Timeline;
using RectangleVideoEditor.ViewModels;

namespace RectangleVideoEditor;

public partial class MainWindow : Window
{
    private readonly FrameRenderer _frameRenderer = new();

    /// <summary>
    /// Describes how an effect clip is being dragged.
    /// </summary>
    private enum TimelineClipDragMode
    {
        Move,
        ResizeLeft,
        ResizeRight
    }

    /// <summary>
    /// Stores the original position of one clip participating in a group drag.
    /// </summary>
    private sealed class TimelineClipDragItem
    {
        public TimelineAudioClipViewModel? AudioClip { get; }
        public TimelineEffectViewModel? EffectClip { get; }

        public int OriginalStartFrame { get; }
        public int OriginalEndFrame { get; }
        public int OriginalTrackIndex { get; }

        public TimelineClipDragItem(
            TimelineAudioClipViewModel clip,
            int originalTrackIndex)
        {
            AudioClip = clip;
            OriginalStartFrame = clip.StartFrame;
            OriginalEndFrame = clip.StartFrame + clip.DurationFrames;
            OriginalTrackIndex = originalTrackIndex;
        }

        public TimelineClipDragItem(
            TimelineEffectViewModel clip,
            int originalTrackIndex)
        {
            EffectClip = clip;
            OriginalStartFrame = clip.StartFrame;
            OriginalEndFrame = clip.StartFrame + clip.DurationFrames;
            OriginalTrackIndex = originalTrackIndex;
        }

        public void SetStartFrame(int startFrame)
        {
            if (AudioClip != null)
                AudioClip.StartFrame = startFrame;
            else if (EffectClip != null)
                EffectClip.StartFrame = startFrame;
        }
    }

    // The clips participating in the current group drag.
    private readonly List<TimelineClipDragItem> _draggedTimelineClips = new();

    // The original start frame of the clip used to initiate the group drag.
    private int _draggedAnchorOriginalStartFrame;

    private int _draggedAnchorOriginalTrackIndex;

    // The marker currently being dragged.
    private TimelineMarkerViewModel? _draggedTimelineMarker;

    // The horizontal distance between the pointer and the marker's frame position.
    private double _markerDragPointerOffsetX;

    // The effect currently being dragged.
    private TimelineEffectViewModel? _draggedEffectClip;

    // The audio clip currently being dragged.
    private TimelineAudioClipViewModel? _draggedAudioClip;

    // The operation currently being performed on the audio clip.
    private TimelineClipDragMode _audioClipDragMode;

    // The horizontal pointer offset used by the audio clip drag.
    private double _audioDragPointerOffsetX;

    // The frame immediately after the audio clip's original final frame.
    private int _audioDragOriginalEndFrame;

    // The pointer used for the current drag operation.
    private IPointer? _dragPointer;

    // The operation currently being performed on the effect clip.
    private TimelineClipDragMode _effectClipDragMode;

    // The horizontal distance between the pointer and the clip's left edge.
    private double __effectDragPointerOffsetX;

    // The frame immediately after the clip's original final frame.
    private int _effectDragOriginalEndFrame;

    // Called whenever the preview viewport size changes.
    private void PreviewViewport_SizeChanged(
        object? sender,
        SizeChangedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        if (!viewModel.PreviewTransform.IsFitEnabled)
            return;

        viewModel.PreviewTransform.FitToViewport(
            viewModel.Project.Width,
            viewModel.Project.Height,
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
    }

    // Called whenever the pointer hovers the video preview viewport,
    // and there's a mouse wheel input.
    private void PreviewViewport_PointerWheelChanged(
        object? sender,
        PointerWheelEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        double currentZoom = viewModel.PreviewTransform.Zoom;

        double zoomFactor = Math.Pow(
            PreviewSettings.ZoomFactorPerWheelStep,
            e.Delta.Y
        );

        double newZoom = currentZoom * zoomFactor;

        // Keep zoom within reasonable limits.
        newZoom = Math.Clamp(
            newZoom,
            PreviewSettings.MinimumZoom,
            PreviewSettings.MaximumZoom
        );

        // Get the cursor position relative to the preview viewport.
        var cursorPosition = e.GetPosition(PreviewViewport);

        viewModel.PreviewTransform.ZoomAt(
            cursorPosition.X,
            cursorPosition.Y,
            newZoom
        );

        e.Handled = true;
    }

    // Called when clicking the button to add a Video track.
    private void AddVideoTrack_Click(
    object? sender,
    Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddVideoTrack();
    }

    // Called when clicking the button to add an Audio track.
    private void AddAudioTrack_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddAudioTrack();
    }

    // Called when clicking a track header.
    private void TrackHeader_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Border border)
            return;

        if (border.DataContext is not TimelineTrackViewModel trackViewModel)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Check whether Shift is currently held.
        bool extendSelection =
            (e.KeyModifiers & KeyModifiers.Shift) != 0;

        viewModel.SelectTrack(trackViewModel, extendSelection);
    }

    // Called when clicking Add beside an audio asset.
    private void AddAudioAssetToTimeline_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not Models.AudioAsset audioAsset)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddAudioClipToAppropriateTrack(audioAsset);
    }

    private void ApplyPaletteColor_Click(
    object? sender,
    RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.DataContext is not PaletteColorViewModel paletteColor)
        {
            return;
        }

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.ApplyPaletteColor(paletteColor);
    }

    // Called when clicking the button to refresh the video preview.
    private void RefreshPreview_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Generate a new preview frame.
        viewModel.RefreshPreview();

        // Render the new frame.
        _frameRenderer.Render(
            VideoCanvas,
            viewModel.PreviewFrame,
            viewModel.Project
        );

        Debug.WriteLine(
            $"Rendered canvas children: {VideoCanvas.Children.Count}"
        );

        Debug.WriteLine(
            $"Canvas dimensions: {VideoCanvas.Bounds.Width}x{VideoCanvas.Bounds.Height}"
        );

        Debug.WriteLine(
            $"Preview zoom: {viewModel.PreviewTransform.Zoom}, " +
            $"Offset: ({viewModel.PreviewTransform.OffsetX}, " +
            $"{viewModel.PreviewTransform.OffsetY})"
        );

        foreach (Control child in VideoCanvas.Children)
        {
            Debug.WriteLine(
                $"Visual element: Bounds={child.Bounds}, " +
                $"IsVisible={child.IsVisible}, Opacity={child.Opacity}"
            );
        }
    }

    // Called when clicking the button to set Fit mode to On.
    private void FitPreview_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.PreviewTransform.FitToViewport(
            viewModel.Project.Width,
            viewModel.Project.Height,
            PreviewViewport.Bounds.Width,
            PreviewViewport.Bounds.Height
        );
    }

    // Called when clicking Save Project in the File menu.
    private void SaveProject_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.SaveProject();
    }

    // Called when clicking Open Project in the File menu.
    private async void OpenProject_Click(
        object? sender,
        RoutedEventArgs e)
    {
        // Open a folder picker.
        IReadOnlyList<IStorageFolder> folders =
            await StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions
                {
                    Title = "Open Project",
                    AllowMultiple = false
                }
            );

        // Stop if the user cancelled the dialog.
        if (folders.Count == 0)
            return;

        // Get the selected folder's local filesystem path.
        string projectDirectory = folders[0].Path.LocalPath;

        // Load the selected project.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.LoadProject(projectDirectory);
    }

    // Called when clicking the audio import option from the menu.
    private async void ImportAudio_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        var selectedFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Import Audio",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("Audio files")
                {
                    Patterns = AudioImportSettings.SupportedExtensions
                        .Select(extension => $"*{extension}")
                        .ToArray()
                }
                }
            }
        );



        // Stop if the user cancelled the file picker.
        if (selectedFiles.Count == 0)
            return;

        // Get the selected file.
        using var selectedFile = selectedFiles[0];

        // Get its local filesystem path.
        string? sourceFilePath = selectedFile.TryGetLocalPath();

        if (sourceFilePath == null)
            return;

        // Get the current project.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the audio file into the project.
        viewModel.ImportAudio(sourceFilePath);
    }


    // Called when clicking the image import option from the menu.
    private async void ImportImage_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Ask the user to select an image file.
        var imageFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Import Image",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("PNG images")
                    {
                        Patterns = new[] { "*.png" }
                    }
                }
            }
        );

        // Stop if the user cancelled.
        if (imageFiles.Count == 0)
            return;

        string? imageFilePath = imageFiles[0].TryGetLocalPath();

        if (imageFilePath == null)
            return;

        // Get the current project ViewModel.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the image into the project.
        viewModel.ImportImage(imageFilePath);
    }


    private async void ImportAnimation_Click(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        // Ask the user to select the animation atlas image.
        var imageFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Select Animation Atlas Image",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("PNG images")
                {
                    Patterns = new[] { "*.png" }
                }
                }
            }
        );

        // Stop if the user cancelled.
        if (imageFiles.Count == 0)
            return;

        string? imageFilePath = imageFiles[0].TryGetLocalPath();

        if (imageFilePath == null)
            return;

        // Ask the user to select the Aseprite JSON metadata.
        var metadataFiles = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Select Animation Metadata",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                new FilePickerFileType("JSON files")
                {
                    Patterns = new[] { "*.json" }
                }
                }
            }
        );

        // Stop if the user cancelled.
        if (metadataFiles.Count == 0)
            return;

        string? metadataFilePath = metadataFiles[0].TryGetLocalPath();

        if (metadataFilePath == null)
            return;

        // Get the current project ViewModel.
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Import the animation into the project.
        viewModel.ImportAnimation(imageFilePath, metadataFilePath);
    }

    // Called when clicking Add beside an available effect.
    private void AddEffectToTimeline_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not Models.LoadedEffectScript effect)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.AddEffectToTimeline(effect);
    }

    private void ClearEffectAssetSlot_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not EffectAssetSlotViewModel assetSlot)
            return;

        assetSlot.SelectedAsset = null;
    }

    private int FindTimelineTrackIndex(
        MainWindowViewModel viewModel,
        ITimelineClipViewModel clip)
    {
        for (int i = 0; i < viewModel.TimelineTracks.Count; i++)
        {
            TimelineTrackViewModel track = viewModel.TimelineTracks[i];

            if (clip is TimelineAudioClipViewModel audioClip &&
                track.AudioClips.Contains(audioClip))
            {
                return i;
            }

            if (clip is TimelineEffectViewModel effectClip &&
                track.Effects.Contains(effectClip))
            {
                return i;
            }
        }

        return -1;
    }

    private int GetHoveredTimelineTrackIndex(
    MainWindowViewModel viewModel,
    PointerEventArgs e)
    {
        if (viewModel.TimelineTracks.Count == 0)
            return -1;

        // Get the pointer's vertical position relative to the timeline workspace.
        double pointerY = e.GetPosition(TimelineWorkspace).Y;

        // Convert the position into the track-lane coordinate system.
        // The marker lane and ruler are above the track lanes.
        double trackAreaY =
            pointerY
            - TimelineSettings.MarkerLaneHeight
            - TimelineSettings.RulerHeight
            + viewModel.TimelineViewport.VerticalScrollOffsetPixels;

        // Treat the marker lane and ruler as hovering over the first track.
        if (trackAreaY < 0)
            return 0;

        int trackIndex = (int)Math.Floor(
            trackAreaY / TimelineSettings.TrackHeight
        );

        // Return -1 when the pointer is below the available track lanes.
        if (trackIndex >= viewModel.TimelineTracks.Count)
            return -1;

        return trackIndex;
    }

    /// <summary>
    /// Captures the original positions of all selected clips.
    /// </summary>
    private void CaptureSelectedTimelineClips(
    MainWindowViewModel viewModel)
    {
        _draggedTimelineClips.Clear();

        foreach (ITimelineClipViewModel clip in viewModel.SelectedTimelineClips)
        {
            int originalTrackIndex =
                FindTimelineTrackIndex(viewModel, clip);

            if (originalTrackIndex < 0)
                continue;

            if (clip is TimelineAudioClipViewModel audioClip)
            {
                _draggedTimelineClips.Add(
                    new TimelineClipDragItem(
                        audioClip,
                        originalTrackIndex
                    )
                );
            }
            else if (clip is TimelineEffectViewModel effectClip)
            {
                _draggedTimelineClips.Add(
                    new TimelineClipDragItem(
                        effectClip,
                        originalTrackIndex
                    )
                );
            }
        }
    }

    private bool MoveSelectedTimelineClipsBetweenTracks(
        MainWindowViewModel viewModel,
        int newAnchorTrackIndex)
    {
        if (_draggedTimelineClips.Count == 0)
            return false;

        // Find the dragged clip among the captured selection.
        TimelineClipDragItem? anchorItem =
            _draggedTimelineClips.FirstOrDefault(
                clip => clip.OriginalTrackIndex ==
                        _draggedAnchorOriginalTrackIndex
            );

        if (anchorItem == null)
            return false;

        int trackCount = viewModel.TimelineTracks.Count;

        // The anchor destination must be valid and compatible
        // with the dragged clip.
        if (newAnchorTrackIndex < 0 ||
            newAnchorTrackIndex >= trackCount)
        {
            return false;
        }

        TimelineTrackType anchorTrackType =
            anchorItem.AudioClip != null
                ? TimelineTrackType.Audio
                : TimelineTrackType.Video;

        if (viewModel.TimelineTracks[newAnchorTrackIndex].Track.Type
            != anchorTrackType)
        {
            return false;
        }

        // Each plan contains one original-track group and its
        // calculated destination.
        var transferPlans =
            new List<(List<TimelineClipDragItem> Clips, int DestinationIndex)>();

        // Group clips by their original track.
        var groups = _draggedTimelineClips
            .GroupBy(clip => clip.OriginalTrackIndex)
            .ToList();

        // First, calculate every destination without moving anything.
        foreach (var group in groups)
        {
            List<TimelineClipDragItem> groupClips = group.ToList();

            TimelineClipDragItem firstClip = groupClips[0];

            TimelineTrackType requiredTrackType =
                firstClip.AudioClip != null
                    ? TimelineTrackType.Audio
                    : TimelineTrackType.Video;

            int destinationIndex;

            if (group.Key == _draggedAnchorOriginalTrackIndex)
            {
                // The anchor group follows the dragged clip directly.
                destinationIndex = newAnchorTrackIndex;
            }
            else
            {
                int originalOffset =
                    group.Key - _draggedAnchorOriginalTrackIndex;

                destinationIndex = FindGroupDestinationTrackIndex(
                    viewModel,
                    newAnchorTrackIndex,
                    originalOffset,
                    requiredTrackType
                );
            }

            // If any group has no valid destination, abort the
            // entire transfer before moving anything.
            if (destinationIndex < 0)
                return false;

            // Make sure every clip still belongs to a timeline track.
            foreach (TimelineClipDragItem clip in groupClips)
            {
                if (clip.AudioClip != null &&
                    FindTimelineTrackIndex(viewModel, clip.AudioClip) < 0)
                {
                    return false;
                }

                if (clip.EffectClip != null &&
                    FindTimelineTrackIndex(viewModel, clip.EffectClip) < 0)
                {
                    return false;
                }
            }

            transferPlans.Add((groupClips, destinationIndex));
        }

        // All destinations are now planned. We can safely perform
        // the transfers.
        foreach (var plan in transferPlans)
        {
            TimelineTrackViewModel destinationTrack =
                viewModel.TimelineTracks[plan.DestinationIndex];

            foreach (TimelineClipDragItem clip in plan.Clips)
            {
                int currentTrackIndex;

                if (clip.AudioClip != null)
                {
                    currentTrackIndex =
                        FindTimelineTrackIndex(viewModel, clip.AudioClip);

                    if (currentTrackIndex == plan.DestinationIndex)
                        continue;

                    if (!viewModel.MoveAudioClipToTrack(
                        clip.AudioClip,
                        destinationTrack))
                    {
                        return false;
                    }
                }
                else if (clip.EffectClip != null)
                {
                    currentTrackIndex =
                        FindTimelineTrackIndex(viewModel, clip.EffectClip);

                    if (currentTrackIndex == plan.DestinationIndex)
                        continue;

                    if (!viewModel.MoveEffectToTrack(
                        clip.EffectClip,
                        destinationTrack))
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private int FindGroupDestinationTrackIndex(
        MainWindowViewModel viewModel,
        int newAnchorTrackIndex,
        int originalOffset,
        TimelineTrackType requiredTrackType)
    {
        int trackCount = viewModel.TimelineTracks.Count;

        bool IsCompatible(int index)
        {
            return index >= 0 &&
                   index < trackCount &&
                   viewModel.TimelineTracks[index].Track.Type == requiredTrackType;
        }

        int preferredIndex = newAnchorTrackIndex + originalOffset;

        // Step 1: Try the exact preferred destination.
        if (IsCompatible(preferredIndex))
            return preferredIndex;

        if (originalOffset > 0)
        {
            // Step 2: Search toward the anchor.
            for (int i = preferredIndex - 1;
                 i > newAnchorTrackIndex;
                 i--)
            {
                if (IsCompatible(i))
                    return i;
            }

            // Step 3: Search the remaining tracks on the
            // original offset side, moving away from the anchor.
            for (int i = preferredIndex + 1;
                 i < trackCount;
                 i++)
            {
                if (IsCompatible(i))
                    return i;
            }

            // Step 4: Search from the anchor outward on the opposite side.
            for (int i = newAnchorTrackIndex;
                 i >= 0;
                 i--)
            {
                if (IsCompatible(i))
                    return i;
            }
        }
        else if (originalOffset < 0)
        {
            // Step 2: Search toward the anchor.
            for (int i = preferredIndex + 1;
                 i < newAnchorTrackIndex;
                 i++)
            {
                if (IsCompatible(i))
                    return i;
            }

            // Step 3: Search the remaining tracks on the
            // original offset side, moving away from the anchor.
            for (int i = preferredIndex - 1;
                 i >= 0;
                 i--)
            {
                if (IsCompatible(i))
                    return i;
            }

            // Step 4: Search from the anchor outward on the opposite side.
            for (int i = newAnchorTrackIndex;
                 i < trackCount;
                 i++)
            {
                if (IsCompatible(i))
                    return i;
            }
        }

        return -1;
    }


    /// <summary>
    /// Moves every captured clip by the same horizontal frame offset.
    /// </summary>
    private void MoveSelectedTimelineClipsHorizontally(
        MainWindowViewModel viewModel,
        int desiredAnchorStartFrame)
    {
        if (_draggedTimelineClips.Count == 0)
            return;

        viewModel.TimelineSnapping.SetActiveSnapAnchor(null);

        // Calculate the requested movement relative to the anchor's
        // original position, rather than its current position.
        int frameDelta =
            desiredAnchorStartFrame - _draggedAnchorOriginalStartFrame;

        // Find the earliest original clip position.
        int earliestStartFrame = _draggedTimelineClips.Min(
            clip => clip.OriginalStartFrame
        );

        // Prevent any clip in the group from moving before frame 0.
        frameDelta = Math.Max(
            frameDelta,
            -earliestStartFrame
        );

        if (viewModel.TimelineSnapping.IsEnabled)
        {
            // Identify the actual clip used to initiate this drag.
            TimelineClipDragItem? anchorItem =
                _draggedTimelineClips.FirstOrDefault(
                    clip =>
                        ReferenceEquals(clip.AudioClip, _draggedAudioClip)
                        || ReferenceEquals(clip.EffectClip, _draggedEffectClip)
                );

            if (anchorItem != null)
            {
                // Build the four moving points in their required priority order.
                int leftmostFrame = _draggedTimelineClips.Min(
                    clip => clip.OriginalStartFrame
                ) + frameDelta;

                int anchorStartFrame =
                    anchorItem.OriginalStartFrame + frameDelta;

                int anchorEndFrame =
                    anchorItem.OriginalEndFrame + frameDelta;

                int rightmostFrame = _draggedTimelineClips.Max(
                    clip => clip.OriginalEndFrame
                ) + frameDelta;

                int[] movingFrames =
                {
                leftmostFrame,
                anchorStartFrame,
                anchorEndFrame,
                rightmostFrame
            };

                var anchors = viewModel.TimelineSnapping.GetAnchors(
                    viewModel.Project,
                    viewModel.TimelineViewport
                );

                // Exclude boundaries belonging to clips in the moving group.
                bool IsEligibleAnchor(TimelineSnapAnchor anchor)
                {
                    foreach (TimelineClipDragItem clip in _draggedTimelineClips)
                    {
                        if (clip.AudioClip != null &&
                            ReferenceEquals(anchor.Source, clip.AudioClip.Clip))
                        {
                            return false;
                        }

                        if (clip.EffectClip != null &&
                            ReferenceEquals(anchor.Source, clip.EffectClip.Effect))
                        {
                            return false;
                        }
                    }

                    return true;
                }

                if (viewModel.TimelineSnapping.TryFindSnap(
                    movingFrames,
                    anchors,
                    viewModel.TimelineViewport.PixelsPerFrame,
                    IsEligibleAnchor,
                    out int snapOffset,
                    out TimelineSnapAnchor? activeAnchor))
                {
                    // Do not allow snapping to move any group member
                    // before frame zero.
                    int snappedFrameDelta = frameDelta + snapOffset;

                    if (snappedFrameDelta >= -earliestStartFrame)
                    {
                        frameDelta = snappedFrameDelta;

                        viewModel.TimelineSnapping.SetActiveSnapAnchor(
                            activeAnchor
                        );
                    }
                }
            }
        }

        // Apply the same movement to every clip.
        foreach (TimelineClipDragItem clip in _draggedTimelineClips)
        {
            clip.SetStartFrame(
                clip.OriginalStartFrame + frameDelta
            );
        }
    }

    private void AudioClip_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Border border)
            return;

        if (border.DataContext is not TimelineAudioClipViewModel audioClip)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Only begin dragging with the left mouse button.
        if (!e.GetCurrentPoint(border).Properties.IsLeftButtonPressed)
            return;

        // Remember which audio clip is being dragged.
        _draggedAudioClip = audioClip;
        _dragPointer = e.Pointer;

        // Determine where the pointer was pressed relative to the clip.
        double clipPointerX = e.GetPosition(border).X;

        // Identify the requested drag operation.
        if (clipPointerX <= TimelineSettings.ClipResizeEdgeWidth)
        {
            _audioClipDragMode = TimelineClipDragMode.ResizeLeft;
        }
        else if (clipPointerX >=
            border.Bounds.Width - TimelineSettings.ClipResizeEdgeWidth)
        {
            _audioClipDragMode = TimelineClipDragMode.ResizeRight;
        }
        else
        {
            _audioClipDragMode = TimelineClipDragMode.Move;
        }

        // Check whether Shift is currently held.
        bool extendSelection =
            (e.KeyModifiers & KeyModifiers.Shift) != 0;

        // Resizing always selects only the grabbed clip.
        // Moving the body can extend the current selection.
        viewModel.SelectTimelineClip(
            audioClip,
            extendSelection &&
            _audioClipDragMode == TimelineClipDragMode.Move
        );

        // Capture the selected clips when moving the group.
        if (_audioClipDragMode == TimelineClipDragMode.Move)
        {
            _draggedAnchorOriginalStartFrame = audioClip.StartFrame;

            _draggedAnchorOriginalTrackIndex =
                FindTimelineTrackIndex(viewModel, audioClip);

            CaptureSelectedTimelineClips(viewModel);
        }
        else
        {
            _draggedTimelineClips.Clear();
        }

        // Measure the pointer position relative to the timeline workspace.
        double pointerX = e.GetPosition(TimelineWorkspace).X;

        // Remember the clip's original right edge.
        _audioDragOriginalEndFrame =
            audioClip.StartFrame + audioClip.DurationFrames;

        // Preserve the pointer's distance from the edge being dragged.
        if (_audioClipDragMode == TimelineClipDragMode.ResizeRight)
        {
            _audioDragPointerOffsetX =
                pointerX - (audioClip.Left + audioClip.Width);
        }
        else
        {
            _audioDragPointerOffsetX = pointerX - audioClip.Left;
        }

        // Keep the resize cursor visible while the pointer is captured.
        if (_audioClipDragMode != TimelineClipDragMode.Move)
        {
            TimelineWorkspace.Cursor =
                new Cursor(StandardCursorType.SizeWestEast);
        }

        // Capture the pointer so we continue receiving events outside the clip.
        e.Pointer.Capture(TimelineWorkspace);

        e.Handled = true;
    }


    private void EffectClip_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Border border)
            return;

        if (border.DataContext is not TimelineEffectViewModel effect)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Only begin dragging with the left mouse button.
        if (!e.GetCurrentPoint(border).Properties.IsLeftButtonPressed)
            return;

        // Remember which effect is being dragged.
        _draggedEffectClip = effect;
        _dragPointer = e.Pointer;

        // Determine where the pointer was pressed relative to the clip.
        double clipPointerX = e.GetPosition(border).X;

        // Identify the requested drag operation.
        if (clipPointerX <= TimelineSettings.ClipResizeEdgeWidth)
        {
            _effectClipDragMode = TimelineClipDragMode.ResizeLeft;
        }
        else if (clipPointerX >=
            border.Bounds.Width - TimelineSettings.ClipResizeEdgeWidth)
        {
            _effectClipDragMode = TimelineClipDragMode.ResizeRight;
        }
        else
        {
            _effectClipDragMode = TimelineClipDragMode.Move;
        }

        // Check whether Shift is currently held.
        bool extendSelection =
            (e.KeyModifiers & KeyModifiers.Shift) != 0;

        // Resizing always selects only the grabbed clip.
        // Moving the body can extend the current selection.
        viewModel.SelectTimelineClip(
            effect,
            extendSelection &&
            _effectClipDragMode == TimelineClipDragMode.Move
        );

        // Capture the selected clips when moving the group.
        if (_effectClipDragMode == TimelineClipDragMode.Move)
        {
            _draggedAnchorOriginalStartFrame = effect.StartFrame;

            _draggedAnchorOriginalTrackIndex =
                FindTimelineTrackIndex(viewModel, effect);

            CaptureSelectedTimelineClips(viewModel);
        }
        else
        {
            _draggedTimelineClips.Clear();
        }

        // Measure the pointer position relative to the stationary timeline workspace.
        double pointerX = e.GetPosition(TimelineWorkspace).X;

        // Remember the clip's original right edge.
        // This remains fixed when resizing the left edge.
        _effectDragOriginalEndFrame = effect.StartFrame + effect.DurationFrames;

        // Preserve the pointer's distance from the edge being dragged.
        if (_effectClipDragMode == TimelineClipDragMode.ResizeRight)
        {
            __effectDragPointerOffsetX = pointerX - (effect.Left + effect.Width);
        }
        else
        {
            __effectDragPointerOffsetX = pointerX - effect.Left;
        }

        // Keep the resize cursor visible while the pointer is captured by the workspace.
        if (_effectClipDragMode != TimelineClipDragMode.Move)
        {
            TimelineWorkspace.Cursor = new Cursor(StandardCursorType.SizeWestEast);
        }

        // Capture the pointer so we continue receiving events outside the clip.
        e.Pointer.Capture(TimelineWorkspace);

        e.Handled = true;
    }

    private void TimelineClip_PointerMoved(
        object? sender,
        PointerEventArgs e)
    {

        // Handle timeline marker dragging first.
        if (_draggedTimelineMarker != null)
        {
            if (_dragPointer != e.Pointer)
                return;

            // Only move the marker while the left mouse button is held.
            if (!e.GetCurrentPoint(TimelineWorkspace)
                .Properties.IsLeftButtonPressed)
            {
                return;
            }

            if (DataContext is not MainWindowViewModel markerViewModel)
                return;

            double markerPointerX = e.GetPosition(TimelineWorkspace).X;

            double markerDesiredX =
                markerPointerX - _markerDragPointerOffsetX;

            int markerDesiredFrame =
                markerViewModel.TimelineViewport
                    .GetFrameAtViewportPixelPosition(markerDesiredX);

            // Clear the previous snap target.
            markerViewModel.TimelineSnapping.SetActiveSnapAnchor(null);

            // Apply snapping when enabled.
            if (markerViewModel.TimelineSnapping.IsEnabled)
            {
                var movingFrames = new[] { markerDesiredFrame };

                var anchors = markerViewModel.TimelineSnapping.GetAnchors(
                    markerViewModel.Project,
                    markerViewModel.TimelineViewport
                );

                if (markerViewModel.TimelineSnapping.TryFindSnap(
                    movingFrames,
                    anchors,
                    markerViewModel.TimelineViewport.PixelsPerFrame,
                    anchor =>
                        anchor.Type != TimelineSnapAnchorType.Marker
                        || !ReferenceEquals(
                            anchor.Source,
                            _draggedTimelineMarker.Marker
                        ),
                    out int frameOffset,
                    out TimelineSnapAnchor? activeAnchor))
                {
                    markerDesiredFrame += frameOffset;

                    markerViewModel.TimelineSnapping.SetActiveSnapAnchor(
                        activeAnchor
                    );
                }
            }

            // Update the marker's position.
            _draggedTimelineMarker.SetFrame(markerDesiredFrame);

            // Moving one marker can change the available label width of every marker.
            foreach (TimelineMarkerViewModel item in markerViewModel.TimelineMarkerViewModels)
            {
                item.RefreshLayout();
            }

            return;
        }

        // Handle audio clip dragging.
        if (_draggedAudioClip != null)
        {
            if (_dragPointer != e.Pointer)
                return;

            // Only move the audio clip while the left mouse button is held.
            if (!e.GetCurrentPoint(TimelineWorkspace)
                .Properties.IsLeftButtonPressed)
            {
                return;
            }

            if (DataContext is not MainWindowViewModel audioViewModel)
                return;

            double audioPointerX = e.GetPosition(TimelineWorkspace).X;

            double audioDesiredX =
                audioPointerX - _audioDragPointerOffsetX;

            int audioDesiredFrame =
                audioViewModel.TimelineViewport
                    .GetFrameAtViewportPixelPosition(audioDesiredX);

            switch (_audioClipDragMode)
            {
                case TimelineClipDragMode.Move:
                    {
                        MoveSelectedTimelineClipsHorizontally(
                            audioViewModel,
                            audioDesiredFrame
                        );

                        break;
                    }

                case TimelineClipDragMode.ResizeLeft:
                    {
                        int snappedFrame = GetSnappedClipEdgeFrame(
                            audioViewModel,
                            audioDesiredFrame,
                            _draggedAudioClip.Clip,
                            TimelineSnapAnchorType.ClipStart
                        );

                        int newStartFrame = Math.Clamp(
                            snappedFrame,
                            0,
                            _audioDragOriginalEndFrame - 1
                        );

                        _draggedAudioClip.StartFrame = newStartFrame;
                        _draggedAudioClip.DurationFrames =
                            _audioDragOriginalEndFrame - newStartFrame;

                        break;
                    }

                case TimelineClipDragMode.ResizeRight:
                    {
                        int snappedFrame = GetSnappedClipEdgeFrame(
                            audioViewModel,
                            audioDesiredFrame,
                            _draggedAudioClip.Clip,
                            TimelineSnapAnchorType.ClipEnd
                        );

                        int newEndFrame = Math.Max(
                            snappedFrame,
                            _draggedAudioClip.StartFrame + 1
                        );

                        _draggedAudioClip.DurationFrames =
                            newEndFrame - _draggedAudioClip.StartFrame;

                        break;
                    }
            }

            RegisterCurrentDragClipEndFrames(audioViewModel);

            // Track transfers are only allowed when moving the clip body.
            if (_audioClipDragMode == TimelineClipDragMode.Move)
            {
                int trackIndex = GetHoveredTimelineTrackIndex(
                    audioViewModel,
                    e
                );

                if (trackIndex >= 0)
                {
                    MoveSelectedTimelineClipsBetweenTracks(
                        audioViewModel,
                        trackIndex
                    );
                }
            }

            return;
        }


        // Then handle effect clip dragging.
        if (_draggedEffectClip == null)
            return;

        if (_dragPointer != e.Pointer)
            return;

        // Only move the effect while the left mouse button is held.
        if (!e.GetCurrentPoint(TimelineWorkspace)
            .Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Get the pointer's current horizontal position in the timeline workspace.
        double pointerX = e.GetPosition(TimelineWorkspace).X;

        // Calculate the horizontal position of the edge or body being dragged.
        double desiredX = pointerX - __effectDragPointerOffsetX;

        // Convert the desired position from pixels to a timeline frame.
        int desiredFrame =
            viewModel.TimelineViewport
                .GetFrameAtViewportPixelPosition(desiredX);

        switch (_effectClipDragMode)
        {
            case TimelineClipDragMode.Move:
                {
                    MoveSelectedTimelineClipsHorizontally(
                        viewModel,
                        desiredFrame
                    );

                    break;
                }

            case TimelineClipDragMode.ResizeLeft:
                {
                    int snappedFrame = GetSnappedClipEdgeFrame(
                        viewModel,
                        desiredFrame,
                        _draggedEffectClip.Effect,
                        TimelineSnapAnchorType.ClipStart
                    );

                    // Keep the original right edge fixed.
                    // The left edge cannot reach or pass that right edge.
                    int newStartFrame = Math.Clamp(
                        snappedFrame,
                        0,
                        _effectDragOriginalEndFrame - 1
                    );

                    _draggedEffectClip.StartFrame = newStartFrame;
                    _draggedEffectClip.DurationFrames =
                        _effectDragOriginalEndFrame - newStartFrame;

                    break;
                }

            case TimelineClipDragMode.ResizeRight:
                {
                    int snappedFrame = GetSnappedClipEdgeFrame(
                        viewModel,
                        desiredFrame,
                        _draggedEffectClip.Effect,
                        TimelineSnapAnchorType.ClipEnd
                    );

                    // Keep the original start frame fixed.
                    // The duration must remain at least one frame.
                    int newEndFrame = Math.Max(
                        snappedFrame,
                        _draggedEffectClip.StartFrame + 1
                    );

                    _draggedEffectClip.DurationFrames =
                        newEndFrame - _draggedEffectClip.StartFrame;

                    break;
                }
        }

        RegisterCurrentDragClipEndFrames(viewModel);

        // Track transfers are only allowed when moving the clip body.
        if (_effectClipDragMode == TimelineClipDragMode.Move)
        {
            int trackIndex = GetHoveredTimelineTrackIndex(
                viewModel,
                e
            );

            if (trackIndex >= 0)
            {
                MoveSelectedTimelineClipsBetweenTracks(
                    viewModel,
                    trackIndex
                );
            }
        }
    }



    private void TimelineClip_PointerReleased(
        object? sender,
        PointerReleasedEventArgs e)
    {
        if (_dragPointer != e.Pointer)
            return;

        // Release pointer capture.
        e.Pointer.Capture(null);

        // Restore the workspace cursor.
        TimelineWorkspace.Cursor = null;

        // Clear the active snap indicator.
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.TimelineSnapping.SetActiveSnapAnchor(null);
        }

        // Clear the drag state.
        _draggedAudioClip = null;
        _draggedEffectClip = null;
        _draggedTimelineMarker = null;
        _dragPointer = null;
        _draggedTimelineClips.Clear();
    }

    private int GetSnappedClipEdgeFrame(
        MainWindowViewModel viewModel,
        int desiredFrame,
        object clipSource,
        TimelineSnapAnchorType movingEdgeType)
    {
        viewModel.TimelineSnapping.SetActiveSnapAnchor(null);

        if (!viewModel.TimelineSnapping.IsEnabled)
            return desiredFrame;

        var movingFrames = new[] { desiredFrame };

        var anchors = viewModel.TimelineSnapping.GetAnchors(
            viewModel.Project,
            viewModel.TimelineViewport
        );

        if (viewModel.TimelineSnapping.TryFindSnap(
            movingFrames,
            anchors,
            viewModel.TimelineViewport.PixelsPerFrame,
            anchor =>
                anchor.Type != movingEdgeType
                || !ReferenceEquals(anchor.Source, clipSource),
            out int frameOffset,
            out TimelineSnapAnchor? activeAnchor))
        {
            viewModel.TimelineSnapping.SetActiveSnapAnchor(activeAnchor);

            return desiredFrame + frameOffset;
        }

        return desiredFrame;
    }

    private void TimelineClip_PointerMovedOver(object? sender, PointerEventArgs e)
    {
        if (sender is not Border border ||
            _draggedEffectClip != null ||
            _draggedAudioClip != null)
        {
            return;
        }

        double pointerX = e.GetPosition(border).X;

        bool isOverResizeEdge =
            pointerX <= TimelineSettings.ClipResizeEdgeWidth
            || pointerX >= border.Bounds.Width - TimelineSettings.ClipResizeEdgeWidth;

        border.Cursor = isOverResizeEdge
            ? new Cursor(StandardCursorType.SizeWestEast)
            : new Cursor(StandardCursorType.Arrow);
    }

    private void TimelineClip_PointerExited(object? sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.Cursor = null;
        }
    }

    private void TimelineWorkspace_PointerWheelChanged(
        object? sender,
        PointerWheelEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        double zoomFactor = Math.Pow(
            TimelineSettings.ZoomFactorPerWheelStep,
            e.Delta.Y
        );

        viewModel.TimelineViewport.ZoomAtCursor(
            TimelineWorkspace.Bounds.Width,
            zoomFactor
        );

        e.Handled = true;
    }

    private void TimelineRuler_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        // Only respond to left mouse clicks.
        if (sender is not Control ruler)
            return;

        if (!e.GetCurrentPoint(ruler).Properties.IsLeftButtonPressed)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Get the pointer's horizontal position relative to the ruler.
        var pointerPosition = e.GetPosition(ruler);

        // Convert that position into the nearest timeline frame.
        int frame =
            viewModel.TimelineViewport.GetFrameAtViewportPixelPosition(
                pointerPosition.X
            );

        // Keep the cursor inside the current timeline boundary.
        frame = Math.Clamp(
            frame,
            0,
            viewModel.TimelineViewport.MaximumTimelineFrame
        );

        // Clear any previous snap target.
        viewModel.TimelineSnapping.SetActiveSnapAnchor(null);

        // Attempt to snap the cursor to an available timeline anchor.
        if (viewModel.TimelineSnapping.IsEnabled)
        {
            var movingFrames = new[] { frame };

            var anchors = viewModel.TimelineSnapping.GetAnchors(
                viewModel.Project,
                viewModel.TimelineViewport
            );

            if (viewModel.TimelineSnapping.TryFindSnap(
                movingFrames,
                anchors,
                viewModel.TimelineViewport.PixelsPerFrame,
                null,
                out int frameOffset,
                out TimelineSnapAnchor? activeAnchor))
            {
                frame += frameOffset;

                viewModel.TimelineSnapping.SetActiveSnapAnchor(
                    activeAnchor
                );
            }
        }

        // Keep the cursor inside the current timeline boundary.
        frame = Math.Clamp(
            frame,
            0,
            viewModel.TimelineViewport.MaximumTimelineFrame
        );

        // Reposition the timeline cursor.
        viewModel.TimelineViewport.TimelineCursorFrame = frame;

        // The cursor repositioning action is complete.
        // This causes the snap anchor indicator to never appear while repositioning
        // the cursor with the current implementation. Might want to adjust that
        // if we eventually change the cursor movement logic.
        viewModel.TimelineSnapping.SetActiveSnapAnchor(null);

        e.Handled = true;
    }


    private void TimelineMarkerLane_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Control markerLane)
            return;

        // Only respond to left-button double-clicks.
        if (!e.GetCurrentPoint(markerLane).Properties.IsLeftButtonPressed)
            return;

        if (e.ClickCount != 2)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Get the pointer's horizontal position relative to the marker lane.
        var pointerPosition = e.GetPosition(markerLane);

        // Convert the position into the nearest timeline frame.
        int frame =
            viewModel.TimelineViewport.GetFrameAtViewportPixelPosition(
                pointerPosition.X
            );

        viewModel.AddTimelineMarker(frame);

        e.Handled = true;
    }

    private void TimelineMarkerHead_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not Control markerHead)
            return;

        if (!e.GetCurrentPoint(markerHead).Properties.IsLeftButtonPressed)
            return;

        if (markerHead.DataContext is not TimelineMarkerViewModel marker)
            return;

        // Remember which marker is being dragged.
        _draggedTimelineMarker = marker;
        _dragPointer = e.Pointer;

        // Preserve the pointer's distance from the marker's frame position.
        double pointerX = e.GetPosition(TimelineWorkspace).X;

        _markerDragPointerOffsetX =
            pointerX - marker.ViewportPosition;

        // Capture the pointer so dragging continues outside the marker head.
        e.Pointer.Capture(TimelineWorkspace);

        // Prevent the marker-lane double-click handler from creating a marker.
        e.Handled = true;
    }

    private void TimelineMarkerName_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (sender is not TextBlock markerName)
            return;

        if (!e.GetCurrentPoint(markerName).Properties.IsLeftButtonPressed)
            return;

        if (e.ClickCount != 2)
            return;

        if (markerName.DataContext is not TimelineMarkerViewModel marker)
            return;

        BeginTimelineMarkerRename(marker);

        // Prevent the marker lane from interpreting this as marker creation.
        e.Handled = true;
    }

    private void TimelineMarkerRename_Click(
    object? sender,
    RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem)
            return;

        if (menuItem.DataContext is not TimelineMarkerViewModel marker)
            return;

        BeginTimelineMarkerRename(marker);
    }

    private void BeginTimelineMarkerRename(
    TimelineMarkerViewModel marker)
    {
        marker.BeginRename();

        // Find the editor belonging to this marker.
        TextBox? editor = this
            .GetVisualDescendants()
            .OfType<TextBox>()
            .FirstOrDefault(
                textBox => ReferenceEquals(
                    textBox.DataContext,
                    marker
                )
            );

        if (editor == null)
            return;

        editor.Focus();
        editor.SelectAll();
    }

    private void TimelineMarkerNameEditor_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        if (sender is not TextBox editor)
            return;

        if (editor.DataContext is not TimelineMarkerViewModel marker)
            return;

        if (e.Key == Key.Enter)
        {
            marker.ConfirmRename();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            marker.CancelRename();
            e.Handled = true;
        }
    }

    private void CancelMarkerRename(
        MainWindowViewModel viewModel,
        TimelineMarkerViewModel? exceptMarker = null)
    {
        foreach (TimelineMarkerViewModel marker
                 in viewModel.TimelineMarkerViewModels)
        {
            if (marker != exceptMarker && marker.IsEditing)
            {
                marker.CancelRename();
            }
        }
    }

    private void TimelineMarkerDelete_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem)
            return;

        if (menuItem.DataContext is not TimelineMarkerViewModel marker)
            return;

        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.DeleteTimelineMarker(marker);
    }

    private void DeleteSelectedEffect_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.DeleteSelectedEffect();
    }

    private void TimelineWorkspace_SizeChanged(
        object? sender,
        SizeChangedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        viewModel.TimelineViewport.UpdateViewportWidth(
            e.NewSize.Width
        );

        viewModel.TimelineViewport.UpdateVerticalViewportHeight(
            e.NewSize.Height
            - TimelineSettings.MarkerLaneHeight
            - TimelineSettings.RulerHeight
        );
    }

    private void MainWindow_PointerPressed(
        object? sender,
        PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
            return;

        // Clicking inside the active editor should not cancel editing.
        if (e.Source is TextBox)
            return;

        CancelMarkerRename(viewModel);
    }

    private void MainWindow_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Delete &&
            e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (DataContext is not MainWindowViewModel viewModel)
                return;

            viewModel.DeleteSelectedEffect();

            e.Handled = true;
        }
    }

    private void RegisterCurrentDragClipEndFrames(
        MainWindowViewModel viewModel)
    {
        // Register the audio clip being dragged or resized.
        if (_draggedAudioClip != null)
        {
            viewModel.TimelineViewport.RegisterClipEndFrame(
                _draggedAudioClip.StartFrame
                + _draggedAudioClip.DurationFrames
            );
        }

        // Register the effect clip being dragged or resized.
        if (_draggedEffectClip != null)
        {
            viewModel.TimelineViewport.RegisterClipEndFrame(
                _draggedEffectClip.StartFrame
                + _draggedEffectClip.DurationFrames
            );
        }

        // Register every clip participating in a group drag.
        foreach (TimelineClipDragItem item in _draggedTimelineClips)
        {
            if (item.AudioClip != null)
            {
                viewModel.TimelineViewport.RegisterClipEndFrame(
                    item.AudioClip.StartFrame
                    + item.AudioClip.DurationFrames
                );
            }
            else if (item.EffectClip != null)
            {
                viewModel.TimelineViewport.RegisterClipEndFrame(
                    item.EffectClip.StartFrame
                    + item.EffectClip.DurationFrames
                );
            }
        }
    }

    public MainWindow()
    {
        InitializeComponent();

        AddHandler(
            InputElement.PointerPressedEvent,
            MainWindow_PointerPressed,
            RoutingStrategies.Tunnel,
            handledEventsToo: true
        );

        // Create the ViewModel.
        var viewModel = new MainWindowViewModel();

        // Associate it with the window.
        DataContext = viewModel;
        viewModel.TimelineViewport.UpdateViewportWidth(
            TimelineWorkspace.Bounds.Width
        );

        // Render the preview.
        // Done here rather than in a ViewModel, since
        // the renderer interacts with Avalonia.
        _frameRenderer.Render(
            VideoCanvas,
            viewModel.PreviewFrame,
            viewModel.Project
        );
    }
}
