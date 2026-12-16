
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;
using RectangleVideoEditor.Preview;
using RectangleVideoEditor.Services.Audio;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Holds the data needed by the main application window.
/// </summary>
public class MainWindowViewModel
{
    public Project Project { get; }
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
        return TimelineAudioClipService.AddClip(
            Project,
            audioAsset,
            audioTrack,
            startFrame
        );
    }

    public MainWindowViewModel()
    {
        // Temporarily generate the test frame.
        var previewTestRunner = new PreviewTestRunner();
        var result = previewTestRunner.CreateTestFrame();

        Project = result.Project;
        PreviewFrame = result.Frame;
    }
}
