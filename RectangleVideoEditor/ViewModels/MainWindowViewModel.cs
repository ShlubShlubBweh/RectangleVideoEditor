
using System.Collections.ObjectModel;
using Avalonia.Remote.Protocol.Designer;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Services.Audio;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel
{
    public Project Project { get; }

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

    // The primary selected track.
    public TimelineTrackViewModel? PrimarySelectedTrack { get; set; }

    public ProcessedFrame PreviewFrame { get; }

    /// <summary>
    /// Controls the visual transformation of the video preview.
    /// </summary>
    public PreviewTransform PreviewTransform { get; } = new();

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

    public MainWindowViewModel()
    {
        // Temporarily generate the test frame.
        var previewTestRunner = new PreviewTestRunner();
        var result = previewTestRunner.CreateTestFrame();

        Project = result.Project;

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
}
