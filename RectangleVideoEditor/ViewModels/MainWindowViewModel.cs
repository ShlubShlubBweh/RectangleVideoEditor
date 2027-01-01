
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Services.Audio;
using RectangleVideoEditor.Timeline;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Project Project { get; private set; }

    private const string TestProjectDirectory =
        @"E:\RectangleVideoEditor projects\TestProject";

    private readonly PreviewService _previewService = new();

    private readonly ScriptPackRuntimeService _scriptPackRuntimeService = new();

    private readonly ProjectInitializer _projectInitializer = new();

    private readonly ProjectPersistenceService _projectPersistenceService = new();

    // All the tracks in the project.
    public ObservableCollection<TimelineTrackViewModel> TimelineTracks { get; } = new();

    // The audio tracks among all the tracks in the project.
    public ObservableCollection<TimelineTrackViewModel> AudioTracks { get; } = new();

    // All animation assets available in the project.
    // Project.AnimationAssets is the authoritative project collection,
    // while this property serves to notify changes to the UI.
    public ObservableCollection<AnimationAsset> AnimationAssets { get; } = new();

    // All currently selected tracks.
    public ObservableCollection<TimelineTrackViewModel> SelectedTracks { get; } = new();

    // All effect scripts available from loaded ScriptPacks.
    public ObservableCollection<LoadedEffectScript> AvailableEffects { get; } = new();

    // Editable UI representations of the rectangle palette colors.
    public ObservableCollection<PaletteColorViewModel> PaletteColors { get; } = new();

    // All currently selected timeline clips, regardless of their type.
    public ObservableCollection<ITimelineClipViewModel> SelectedTimelineClips
    { get; } = new();

    // The collection of viewmodels for the markers in the timeline.
    public ObservableCollection<TimelineMarkerViewModel> TimelineMarkerViewModels { get; }
        = new();

    /// <summary>
    /// Stores the timeline's viewport and coordinate state.
    /// </summary>
    public TimelineViewportState TimelineViewport { get; } = new();

    /// <summary>
    /// Stores the timeline's snapping settings and current snap target.
    /// </summary>
    public TimelineSnappingState TimelineSnapping { get; } = new();

    /// <summary>
    /// Whether a timeline snap target is currently active.
    /// </summary>
    public bool HasActiveSnapAnchor =>
        TimelineSnapping.ActiveSnapAnchor != null;

    /// <summary>
    /// The viewport position of the currently active snap target.
    /// </summary>
    public double ActiveSnapAnchorViewportPosition =>
        TimelineSnapping.ActiveSnapAnchor == null
            ? 0
            : TimelineSnapping.ActiveSnapAnchor.Frame
                * TimelineViewport.PixelsPerFrame
                - TimelineViewport.HorizontalScrollOffsetPixels;

    private TimelineEffectViewModel? _selectedEffect;

    private ITimelineClipViewModel? _primarySelectedTimelineClip;

    /// <summary>
    /// The primary clip in the current timeline selection.
    /// </summary>
    public ITimelineClipViewModel? PrimarySelectedTimelineClip
    {
        get => _primarySelectedTimelineClip;

        private set
        {
            if (_primarySelectedTimelineClip == value)
                return;

            // Remove the primary-selection indicator from the previous clip.
            if (_primarySelectedTimelineClip != null)
            {
                _primarySelectedTimelineClip.IsPrimarySelected = false;
            }

            _primarySelectedTimelineClip = value;

            // Give the new primary clip its indicator.
            if (_primarySelectedTimelineClip != null)
            {
                _primarySelectedTimelineClip.IsPrimarySelected = true;
            }

            OnPropertyChanged();
        }
    }

    public bool HasSelectedEffect => SelectedEffect != null;

    public bool HasNoSelectedEffect => SelectedEffect == null;

    public TimelineEffectViewModel? SelectedEffect
    {
        get => _selectedEffect;

        private set
        {
            if (_selectedEffect == value)
                return;

            _selectedEffect = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedEffect));
            OnPropertyChanged(nameof(HasNoSelectedEffect));
        }
    }

    // The primary selected track.
    public TimelineTrackViewModel? PrimarySelectedTrack { get; set; }

    public ProcessedFrame PreviewFrame { get; private set; } = null!;

    /// <summary>
    /// Controls the visual transformation of the video preview.
    /// </summary>
    public PreviewTransform PreviewTransform { get; } = new();

    private ScriptPackRuntimeCatalog _runtimeCatalog = null!;

    public void AddVideoTrack()
    {
        // Count the existing video tracks.
        int videoTrackCount = 0;

        foreach (var track in Project.Tracks)
        {
            if (track.Type == TimelineTrackType.Video)
            {
                videoTrackCount++;
            }
        }

        // Create a new video track.
        var newTrack = new TimelineTrack
        {
            Name = $"Video {videoTrackCount + 1}",
            Type = TimelineTrackType.Video
        };

        Project.Tracks.Add(newTrack);
        TimelineTracks.Add(new TimelineTrackViewModel(newTrack));
    }

    public void AddAudioTrack()
    {
        // Count the existing audio tracks.
        int audioTrackCount = 0;

        foreach (var track in Project.Tracks)
        {
            if (track.Type == TimelineTrackType.Audio)
            {
                audioTrackCount++;
            }
        }

        // Create a new audio track.
        var newTrack = new TimelineTrack
        {
            Name = $"Audio {audioTrackCount + 1}",
            Type = TimelineTrackType.Audio
        };

        Project.Tracks.Add(newTrack);

        var trackViewModel = new TimelineTrackViewModel(newTrack);

        TimelineTracks.Add(trackViewModel);
        AudioTracks.Add(trackViewModel);

        // Select this track if no track is currently selected.
        if (PrimarySelectedTrack == null)
        {
            SelectedTracks.Add(trackViewModel);
            PrimarySelectedTrack = trackViewModel;

            trackViewModel.IsSelected = true;
            trackViewModel.IsPrimarySelected = true;
        }
    }



    /// <summary>
    /// Creates a marker at the specified timeline frame.
    /// </summary>
    public void AddTimelineMarker(int frame)
    {
        frame = Math.Clamp(
            frame,
            0,
            TimelineViewport.MaximumTimelineFrame
        );

        // Find the smallest positive marker number that is not already used.
        var usedMarkerNumbers = Project.TimelineMarkers
            .Select(marker => marker.MarkerNumber)
            .ToHashSet();

        long markerNumber = 1;

        while (usedMarkerNumbers.Contains(markerNumber))
        {
            markerNumber++;
        }

        var marker = new TimelineMarker
        {
            Name = $"Marker {markerNumber}",
            Frame = frame,
            MarkerNumber = markerNumber
        };

        Project.TimelineMarkers.Add(marker);

        // Insert the new ViewModel according to marker drawing priority.
        int insertionIndex = 0;

        while (
            insertionIndex < TimelineMarkerViewModels.Count
            && TimelineMarkerViewModels[insertionIndex].Marker.MarkerNumber
                < marker.MarkerNumber)
        {
            insertionIndex++;
        }

        TimelineMarkerViewModels.Insert(
            insertionIndex,
            new TimelineMarkerViewModel(
                marker,
                TimelineViewport,
                Project.TimelineMarkers
            )
        );

        // Recalculate the available label width of every marker.
        foreach (TimelineMarkerViewModel markerViewModel in TimelineMarkerViewModels)
        {
            markerViewModel.RefreshLayout();
        }
    }

    public void DeleteTimelineMarker(TimelineMarkerViewModel markerViewModel)
    {
        if (!TimelineMarkerViewModels.Contains(markerViewModel))
            return;

        Project.TimelineMarkers.Remove(markerViewModel.Marker);
        TimelineMarkerViewModels.Remove(markerViewModel);

        // Recalculate the available label widths of the remaining markers.
        foreach (TimelineMarkerViewModel marker in TimelineMarkerViewModels)
        {
            marker.RefreshLayout();
        }
    }

    /// <summary>
    /// Selects a track, optionally extending the current selection.
    /// </summary>
    public void SelectTrack(
        TimelineTrackViewModel track,
        bool extendSelection)
    {
        // Replace the current selection if it is not being extended.
        if (!extendSelection)
        {
            SelectedTracks.Clear();
        }

        // Add the track if it isn't already selected.
        if (!SelectedTracks.Contains(track))
        {
            SelectedTracks.Add(track);
        }

        // Update the visual selection state of every track.
        foreach (TimelineTrackViewModel trackViewModel in TimelineTracks)
        {
            trackViewModel.IsSelected = SelectedTracks.Contains(trackViewModel);

            trackViewModel.IsPrimarySelected =
                trackViewModel == track;
        }

        // The clicked track becomes the primary selected track.
        PrimarySelectedTrack = track;
    }


    public AudioAsset ImportAudio(string sourceFilePath)
    {
        var importer = new AudioAssetImporter();

        return importer.ImportAudio(
            Project,
            sourceFilePath
        );
    }

    public AnimationAsset ImportAnimation(
        string imageFilePath,
        string metadataFilePath)
    {
        var importer = new AnimationAssetImporter();

        AnimationAsset asset = importer.Import(
            imageFilePath,
            metadataFilePath,
            Project
        );

        Project.AnimationAssets.Add(asset);

        // Update the available choices in every existing effect asset slot.
        foreach (TimelineTrackViewModel track in TimelineTracks)
        {
            foreach (TimelineEffectViewModel effect in track.Effects)
            {
                foreach (EffectAssetSlotViewModel assetSlot in effect.AssetSlots)
                {
                    assetSlot.AddAvailableAsset(asset);
                }
            }
        }

        AnimationAssets.Add(asset);

        return asset;
    }

    public SpriteAsset ImportImage(string sourceFilePath)
    {
        var importer = new SpriteAssetImporter();

        SpriteAsset asset = importer.Import(
            sourceFilePath,
            Project
        );

        Project.SpriteAssets.Add(asset);

        // Update the available choices in every existing effect asset slot.
        foreach (TimelineTrackViewModel track in TimelineTracks)
        {
            foreach (TimelineEffectViewModel effect in track.Effects)
            {
                foreach (EffectAssetSlotViewModel assetSlot in effect.AssetSlots)
                {
                    assetSlot.AddAvailableAsset(asset);
                }
            }
        }

        return asset;
    }

    private void LoadAvailableEffects()
    {
        // Collect the effects from successfully loaded ScriptPacks.
        foreach (LoadedScriptPackRuntime runtime in
            _runtimeCatalog.Packs)
        {
            foreach (LoadedEffectScript effect in runtime.EffectCatalog.Effects)
            {
                AvailableEffects.Add(effect);
            }
        }
    }

    public TimelineAudioClip AddAudioClip(
        AudioAsset audioAsset,
        TimelineTrack audioTrack,
        int startFrame)
    {
        var clip = TimelineAudioClipService.AddClip(
            Project,
            audioAsset,
            audioTrack,
            startFrame
        );

        TimelineViewport.RegisterClipEndFrame(
            clip.StartFrame + clip.DurationFrames
        );

        // Find the ViewModel corresponding to the audio track.
        foreach (var trackViewModel in TimelineTracks)
        {
            if (trackViewModel.Track.Id == audioTrack.Id)
            {
                trackViewModel.AudioClips.Add(
                    new TimelineAudioClipViewModel(
                        clip,
                        audioAsset,
                        Project.FramesPerSecond,
                        TimelineViewport
                    )
                );
                break;
            }
        }

        return clip;
    }

    public TimelineAudioClip AddAudioClipToAppropriateTrack(
        AudioAsset audioAsset)
    {
        TimelineTrackViewModel? audioTrackViewModel = null;

        // Prefer the primary selected track if it is an audio track.
        if (PrimarySelectedTrack?.Track.Type == TimelineTrackType.Audio)
        {
            audioTrackViewModel = PrimarySelectedTrack;
        }
        else
        {
            // Otherwise, find the first available audio track.
            foreach (var trackViewModel in AudioTracks)
            {
                audioTrackViewModel = trackViewModel;
                break;
            }
        }

        // Create an audio track if none exists.
        if (audioTrackViewModel == null)
        {
            AddAudioTrack();

            // The newly created audio track is the last one in the collection.
            audioTrackViewModel = AudioTracks[AudioTracks.Count - 1];
        }

        // Place the audio clip at the beginning of the timeline.
        return AddAudioClip(
            audioAsset,
            audioTrackViewModel.Track,
            0
        );
    }


    public TimelineEffect AddEffectToTimeline(
        LoadedEffectScript effect)
    {
        // Find a suitable video track.
        TimelineTrackViewModel? videoTrackViewModel = null;

        // Prefer the primary selected track if it is a video track.
        if (PrimarySelectedTrack?.Track.Type == TimelineTrackType.Video)
        {
            videoTrackViewModel = PrimarySelectedTrack;
        }
        else
        {
            // Otherwise, find the first available video track.
            foreach (var trackViewModel in TimelineTracks)
            {
                if (trackViewModel.Track.Type == TimelineTrackType.Video)
                {
                    videoTrackViewModel = trackViewModel;
                    break;
                }
            }
        }

        // Create a video track if none exists.
        if (videoTrackViewModel == null)
        {
            AddVideoTrack();

            videoTrackViewModel = TimelineTracks[TimelineTracks.Count - 1];
        }

        // Get the ScriptPack metadata.
        ScriptPackMetadata packMetadata = effect.Pack.Metadata
            ?? throw new InvalidOperationException(
                "The effect's ScriptPack has no metadata."
            );

        // Create an instance of every parameter declared by the effect.
        var parameterInstances =
            new Dictionary<string, EffectParameterInstance>();

        foreach (var parameter in effect.Metadata.Parameters)
        {
            parameterInstances.Add(
                parameter.Key,
                EffectParameterInstanceFactory.Create(parameter.Value)
            );
        }

        // Create the timeline effect.
        var timelineEffect = new TimelineEffect
        {
            PackId = packMetadata.Id,
            PackVersion = packMetadata.Version,
            EffectScriptPath = effect.RelativePath,

            TrackId = videoTrackViewModel.Track.Id,

            StartFrame = 0,
            DurationFrames = 60,

            ParameterInstances = parameterInstances,
            Hitbox = HitboxInstanceFactory.Create(effect.Metadata.Hitbox)
        };


        Project.TimelineEffects.Add(timelineEffect);

        TimelineViewport.RegisterClipEndFrame(
            timelineEffect.StartFrame + timelineEffect.DurationFrames
        );

        // Create the view model used to display this effect.
        var effectViewModel = new TimelineEffectViewModel(
            timelineEffect,
            effect.RelativePath,
            Project.FramesPerSecond,
            effect.Metadata,
            Project,
            TimelineViewport
        );

        // Add it to the corresponding track.
        videoTrackViewModel.Effects.Add(effectViewModel);

        return timelineEffect;

    }

    /// <summary>
    /// Moves an audio clip from its current track to another audio track.
    /// </summary>
    public bool MoveAudioClipToTrack(
        TimelineAudioClipViewModel audioClip,
        TimelineTrackViewModel destinationTrack)
    {
        // Ensure the destination belongs to this project.
        if (!TimelineTracks.Contains(destinationTrack))
            return false;

        // Audio clips can only be placed on audio tracks.
        if (destinationTrack.Track.Type != TimelineTrackType.Audio)
            return false;

        // Find the track currently containing this audio clip.
        TimelineTrackViewModel? sourceTrack = null;

        foreach (TimelineTrackViewModel track in TimelineTracks)
        {
            if (track.AudioClips.Contains(audioClip))
            {
                sourceTrack = track;
                break;
            }
        }

        // The audio clip must already belong to a track.
        if (sourceTrack == null)
            return false;

        // Nothing needs to be done if the destination is its current track.
        if (sourceTrack == destinationTrack)
            return true;

        // Remove the audio clip from its current track.
        sourceTrack.AudioClips.Remove(audioClip);

        // Update the underlying project data.
        audioClip.Clip.TrackId = destinationTrack.Track.Id;

        // Add the audio clip to its new track.
        destinationTrack.AudioClips.Add(audioClip);

        return true;
    }

    /// <summary>
    /// Moves an effect from its current track to another video track.
    /// </summary>
    public bool MoveEffectToTrack(
        TimelineEffectViewModel effect,
        TimelineTrackViewModel destinationTrack)
    {
        // Ensure the destination belongs to this project.
        if (!TimelineTracks.Contains(destinationTrack))
            return false;

        // Effects can only be placed on video tracks.
        if (destinationTrack.Track.Type != TimelineTrackType.Video)
            return false;

        // Find the track currently containing this effect.
        TimelineTrackViewModel? sourceTrack = null;

        foreach (TimelineTrackViewModel track in TimelineTracks)
        {
            if (track.Effects.Contains(effect))
            {
                sourceTrack = track;
                break;
            }
        }

        // The effect must already belong to a track.
        if (sourceTrack == null)
            return false;

        // Nothing needs to be done if the destination is its current track.
        if (sourceTrack == destinationTrack)
            return true;

        // Remove the effect from its current track.
        sourceTrack.Effects.Remove(effect);

        // Update the underlying project data.
        effect.Effect.TrackId = destinationTrack.Track.Id;

        // Add the effect to its new track.
        destinationTrack.Effects.Add(effect);

        return true;
    }

    /// <summary>
    /// Clears the selection of all timeline clips.
    /// </summary>
    public void ClearTimelineClipSelection()
    {
        // Deselect every currently selected clip.
        foreach (ITimelineClipViewModel selectedClip in SelectedTimelineClips)
        {
            selectedClip.IsSelected = false;
        }

        SelectedTimelineClips.Clear();

        // Clear the effect-specific selection property as well.
        PrimarySelectedTimelineClip = null;
        SelectedEffect = null;
    }

    /// <summary>
    /// Selects a timeline clip, optionally extending the current selection.
    /// </summary>
    public void SelectTimelineClip(
        ITimelineClipViewModel clip,
        bool extendSelection = false)
    {
        // Replace the current selection unless it is being extended.
        if (!extendSelection)
        {
            ClearTimelineClipSelection();
        }

        // Add the clip if it isn't already selected.
        if (!SelectedTimelineClips.Contains(clip))
        {
            SelectedTimelineClips.Add(clip);
        }

        // Ensure the clip is visually selected.
        clip.IsSelected = true;

        // The clicked clip becomes the primary selection.
        PrimarySelectedTimelineClip = clip;

        // Keep the effect-specific selection property synchronized.
        SelectedEffect = PrimarySelectedTimelineClip as TimelineEffectViewModel;
    }

    /// <summary>
    /// Selects an effect on the timeline.
    /// </summary>
    public void SelectEffect(
    TimelineEffectViewModel effect,
    bool extendSelection = false)
    {
        SelectTimelineClip(effect, extendSelection);
    }

    public void DeleteSelectedEffect()
    {
        if (SelectedEffect == null)
            return;

        TimelineEffectViewModel effectToDelete = SelectedEffect;

        // Remove the effect from the timeline track.
        foreach (TimelineTrackViewModel track in TimelineTracks)
        {
            track.Effects.Remove(effectToDelete);
        }

        // Remove the effect from the project data.
        Project.TimelineEffects.Remove(effectToDelete.Effect);

        // Clear the selection.
        ClearTimelineClipSelection();
    }

    /// <summary>
    /// Applies an edited hexadecimal value to the project palette.
    /// </summary>
    public bool ApplyPaletteColor(PaletteColorViewModel paletteColor)
    {
        // Ensure the palette index is valid.
        if (paletteColor.ColorIndex < 0 ||
            paletteColor.ColorIndex >= Project.Palette.PaletteColors.Length)
        {
            return false;
        }

        // Parse the hexadecimal color.
        if (!ProjectColor.TryParseHex(
            paletteColor.HexValue,
            out ProjectColor color))
        {
            return false;
        }

        // Update the actual project palette.
        Project.Palette.PaletteColors[paletteColor.ColorIndex] = color;

        // Update the visual color swatch.
        paletteColor.UpdatePreviewBrush(color);

        // Replace the entered text with its standardized representation.
        paletteColor.HexValue = color.ToHexString();

        return true;
    }

    public void SaveProject()
    {
        _projectPersistenceService.SaveProject(Project);
    }

    public void LoadProject(string projectDirectory)
    {
        Project = _projectPersistenceService.LoadProject(projectDirectory);

        InitializeProjectState();
    }

    public void RefreshPreview()
    {
        PreviewFrame = _previewService.GeneratePreviewFrame(
            Project,
            _runtimeCatalog
        );

        OnPropertyChanged(nameof(PreviewFrame));
    }

    private void InitializeProjectState()
    {
        // Clear the existing ViewModel collections.
        TimelineTracks.Clear();
        AudioTracks.Clear();
        AnimationAssets.Clear();
        AvailableEffects.Clear();
        SelectedTracks.Clear();
        PaletteColors.Clear();
        
        ClearTimelineClipSelection();

        PrimarySelectedTrack = null;

        // Reset the timeline viewport for the current project.
        TimelineViewport.ResetForProject(Project);

        // Create a ViewModel for each color in the project palette.
        for (int i = 0; i < Project.Palette.PaletteColors.Length; i++)
        {
            ProjectColor color = Project.Palette.PaletteColors[i];

            PaletteColors.Add(
                new PaletteColorViewModel(
                    i,
                    color.ToHexString()
                )
            );
        }

        // Load ScriptPacks for the current project.
        _runtimeCatalog =
            _scriptPackRuntimeService.LoadRuntimeCatalog(Project);

        // Generate the initial preview.
        PreviewFrame = _previewService.GeneratePreviewFrame(
            Project,
            _runtimeCatalog
        );

        // Load the available effects.
        LoadAvailableEffects();

        // Create a ViewModel for each track in the project.
        foreach (var track in Project.Tracks)
        {
            var trackViewModel = new TimelineTrackViewModel(track);

            TimelineTracks.Add(trackViewModel);

            if (track.Type == TimelineTrackType.Audio)
            {
                AudioTracks.Add(trackViewModel);

                // Select the first available audio track.
                if (PrimarySelectedTrack == null)
                {
                    SelectedTracks.Add(trackViewModel);
                    PrimarySelectedTrack = trackViewModel;

                    trackViewModel.IsSelected = true;
                    trackViewModel.IsPrimarySelected = true;
                }
            }
        }

        // Reconstruct the ViewModels for saved audio clips.
        foreach (TimelineAudioClip clip in Project.TimelineAudioClips)
        {
            // Find the track containing this audio clip.
            TimelineTrackViewModel? trackViewModel = null;

            foreach (TimelineTrackViewModel candidate in TimelineTracks)
            {
                if (candidate.Track.Id == clip.TrackId)
                {
                    trackViewModel = candidate;
                    break;
                }
            }

            if (trackViewModel == null)
            {
                throw new InvalidOperationException(
                    $"Could not find track '{clip.TrackId}' for an audio clip."
                );
            }

            // Find the audio asset used by this clip.
            AudioAsset? audioAsset = null;

            foreach (AudioAsset candidate in Project.AudioAssets)
            {
                if (candidate.Id == clip.AudioAssetId)
                {
                    audioAsset = candidate;
                    break;
                }
            }

            if (audioAsset == null)
            {
                throw new InvalidOperationException(
                    $"Could not find audio asset '{clip.AudioAssetId}'."
                );
            }

            // Recreate the ViewModel and add it to the appropriate track.
            trackViewModel.AudioClips.Add(
                new TimelineAudioClipViewModel(
                    clip,
                    audioAsset,
                    Project.FramesPerSecond,
                    TimelineViewport
                )
            );
        }

        // Reconstruct the ViewModels for saved effect clips.
        foreach (TimelineEffect effect in Project.TimelineEffects)
        {
            // Find the track containing this effect.
            TimelineTrackViewModel? trackViewModel = null;

            foreach (TimelineTrackViewModel candidate in TimelineTracks)
            {
                if (candidate.Track.Id == effect.TrackId)
                {
                    trackViewModel = candidate;
                    break;
                }
            }

            if (trackViewModel == null)
            {
                throw new InvalidOperationException(
                    $"Could not find track '{effect.TrackId}' for an effect clip."
                );
            }

            // Find the ScriptPack used by this effect.
            if (!_runtimeCatalog.TryGetPack(
                effect.PackId,
                effect.PackVersion,
                out LoadedScriptPackRuntime? packRuntime) ||
                packRuntime == null)
            {
                throw new InvalidOperationException(
                    $"Could not find ScriptPack '{effect.PackId}' " +
                    $"version '{effect.PackVersion}'."
                );
            }

            // Find the effect script inside that ScriptPack.
            LoadedEffectScript? effectScript =
                packRuntime.EffectCatalog.Effects.Find(candidate =>
                    string.Equals(
                        candidate.RelativePath,
                        effect.EffectScriptPath,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

            if (effectScript == null)
            {
                throw new InvalidOperationException(
                    $"Could not find effect script '{effect.EffectScriptPath}'."
                );
            }

            // Recreate the ViewModel and add it to the appropriate track.
            trackViewModel.Effects.Add(
                new TimelineEffectViewModel(
                    effect,
                    effectScript.RelativePath,
                    Project.FramesPerSecond,
                    effectScript.Metadata,
                    Project,
                    TimelineViewport
                )
            );
        }

        // Populate the marker collection.
        TimelineMarkerViewModels.Clear();

        foreach (var marker in Project.TimelineMarkers
            .OrderBy(marker => marker.MarkerNumber))
        {
            TimelineMarkerViewModels.Add(
                new TimelineMarkerViewModel(
                    marker,
                    TimelineViewport,
                    Project.TimelineMarkers
                )
            );
        }

        // Populate the animation asset collection.
        foreach (AnimationAsset asset in Project.AnimationAssets)
        {
            AnimationAssets.Add(asset);
        }

        // Notify the UI that the project and preview have changed.
        OnPropertyChanged(nameof(Project));
        OnPropertyChanged(nameof(PreviewFrame));
    }

    public MainWindowViewModel()
    {
        // Temporarily initialize a test project.
        Project = _projectInitializer.CreateProject(TestProjectDirectory);

        TimelineTracks.CollectionChanged += (_, _) =>
        {
            TimelineViewport.UpdateTimelineTrackCount(
                TimelineTracks.Count
            );
        };

        TimelineSnapping.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName ==
                nameof(TimelineSnappingState.ActiveSnapAnchor))
            {
                OnPropertyChanged(nameof(HasActiveSnapAnchor));
                OnPropertyChanged(nameof(ActiveSnapAnchorViewportPosition));
            }
        };

        TimelineViewport.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TimelineViewportState.PixelsPerFrame)
                || e.PropertyName == nameof(TimelineViewportState.HorizontalScrollOffsetPixels))
            {
                OnPropertyChanged(nameof(ActiveSnapAnchorViewportPosition));
            }
        };

        InitializeProjectState();
    }

    private void OnPropertyChanged(
    [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}
