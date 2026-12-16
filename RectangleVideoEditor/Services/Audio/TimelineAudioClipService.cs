using System;
using System.Linq;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Services.Audio;

/// <summary>
/// Handles the insertion of audio clips into a project.
/// </summary>
public static class TimelineAudioClipService
{
    /// <summary>
    /// Creates an audio clip and adds it to the project timeline.
    /// </summary>
    public static TimelineAudioClip AddClip(
        Project project,
        AudioAsset audioAsset,
        TimelineTrack audioTrack,
        int startFrame)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(audioAsset);
        ArgumentNullException.ThrowIfNull(audioTrack);

        bool assetBelongsToProject = project.AudioAssets.Any(
            asset => asset.Id == audioAsset.Id
        );

        if (!assetBelongsToProject)
        {
            throw new ArgumentException(
                "The audio asset does not belong to this project.",
                nameof(audioAsset)
            );
        }

        bool trackBelongsToProject = project.Tracks.Any(
            track => track.Id == audioTrack.Id
        );

        if (!trackBelongsToProject)
        {
            throw new ArgumentException(
                "The audio track does not belong to this project.",
                nameof(audioTrack)
            );
        }

        TimelineAudioClip clip = TimelineAudioClipFactory.Create(
            audioAsset,
            audioTrack,
            startFrame,
            project
        );

        project.TimelineAudioClips.Add(clip);

        return clip;
    }
}