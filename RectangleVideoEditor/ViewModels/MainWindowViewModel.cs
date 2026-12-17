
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
    public ObservableCollection<TimelineTrackViewModel> TimelineTracks { get; }
    = new();
    // The audio tracks among all the tracks in the project.
    public ObservableCollection<TimelineTrackViewModel> AudioTracks { get; }
    = new();
    public TimelineTrackViewModel? SelectedAudioTrack { get; set; }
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

        // Select this track if no audio track is currently selected.
        SelectedAudioTrack ??= trackViewModel;
    }



    public AudioAsset ImportAudio(string sourceFilePath)
    {
        var importer = new AudioAssetImporter();

        return importer.ImportAudio(
            Project,
            sourceFilePath
        );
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

    public TimelineAudioClip AddAudioClipToFirstAudioTrack(
    AudioAsset audioAsset)
    {
        TimelineTrack? audioTrack = null;

        // Find the first existing audio track.
        foreach (var track in Project.Tracks)
        {
            if (track.Type == TimelineTrackType.Audio)
            {
                audioTrack = track;
                break;
            }
        }

        // Create an audio track if none exists.
        if (audioTrack == null)
        {
            AddAudioTrack();

            // Find the newly created audio track.
            foreach (var track in Project.Tracks)
            {
                if (track.Type == TimelineTrackType.Audio)
                {
                    audioTrack = track;
                    break;
                }
            }
        }

        // Place the audio clip at the beginning of the timeline.
        return AddAudioClip(audioAsset, audioTrack!, 0);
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
                SelectedAudioTrack ??= trackViewModel;
            }
        }

        PreviewFrame = result.Frame;
    }
}
