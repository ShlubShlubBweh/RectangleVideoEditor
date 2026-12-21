
using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Remote.Protocol.Designer;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Services.Audio;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Project Project { get; }

    private readonly PreviewTestRunner _previewTestRunner = new();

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

    private TimelineEffectViewModel? _selectedEffect;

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

    public ProcessedFrame PreviewFrame { get; private set; }

    /// <summary>
    /// Controls the visual transformation of the video preview.
    /// </summary>
    public PreviewTransform PreviewTransform { get; } = new();

    private readonly ScriptPackRuntimeCatalog _runtimeCatalog;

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
        AnimationAssets.Add(asset);

        return asset;
    }

    private void LoadAvailableEffects()
    {
        if (Project.Paths == null)
            return;

        // Discover installed ScriptPacks.
        var discoveryService = new ScriptPackDiscoveryService();

        ScriptPackDiscoveryResult discoveryResult =
            discoveryService.Discover(Project.Paths);

        // Resolve ScriptPack dependencies.
        var dependencyResolver = new ScriptPackDependencyResolver();

        ScriptPackResolutionResult resolution =
            dependencyResolver.Resolve(discoveryResult);

        // Load the ScriptPacks that are usable at runtime.
        var runtimeLoader = new ScriptPackRuntimeLoader();

        ScriptPackRuntimeLoadResult runtimeResult =
            runtimeLoader.Load(resolution);

        // Collect the effects from successfully loaded ScriptPacks.
        foreach (ResolvedScriptPack resolvedPack in resolution.Packs)
        {
            ScriptPackMetadata? metadata = resolvedPack.Metadata;

            if (metadata == null)
                continue;

            if (!runtimeResult.Catalog.TryGetPack(
                metadata.Id,
                metadata.Version,
                out LoadedScriptPackRuntime? runtime))
            {
                continue;
            }

            if (runtime == null)
                continue;

            foreach (LoadedEffectScript effect in runtime.Effects.Effects)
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

        // Find the ViewModel corresponding to the audio track.
        foreach (var trackViewModel in TimelineTracks)
        {
            if (trackViewModel.Track.Id == audioTrack.Id)
            {
                trackViewModel.AudioClips.Add(
                    new TimelineAudioClipViewModel(
                        clip,
                        audioAsset,
                        Project.FramesPerSecond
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
        };


        Project.TimelineEffects.Add(timelineEffect);

        // Create the view model used to display this effect.
        var effectViewModel = new TimelineEffectViewModel(
            timelineEffect,
            effect.RelativePath,
            Project.FramesPerSecond,
            effect.Metadata
        );

        // Add it to the corresponding track.
        videoTrackViewModel.Effects.Add(effectViewModel);

        return timelineEffect;

    }

    public void SelectEffect(TimelineEffectViewModel effect)
    {
        // Deselect the previously selected effect.
        if (SelectedEffect != null)
        {
            SelectedEffect.IsSelected = false;
        }

        // Select the new effect.
        SelectedEffect = effect;
        SelectedEffect.IsSelected = true;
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
        SelectedEffect = null;
    }

    public void RefreshPreview()
    {
        PreviewFrame = _previewTestRunner.GeneratePreviewFrame(
            Project,
            _runtimeCatalog
        );

        OnPropertyChanged(nameof(PreviewFrame));
    }

    public MainWindowViewModel()
    {
        // Temporarily generate the test frame.
        var result = _previewTestRunner.CreateTestFrame();

        Project = result.Project;
        _runtimeCatalog = result.RuntimeCatalog;

        LoadAvailableEffects();

        // Create a ViewModel for each track already in the project.
        // Create a ViewModel for each track already in the project.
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

        PreviewFrame = result.Frame;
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
