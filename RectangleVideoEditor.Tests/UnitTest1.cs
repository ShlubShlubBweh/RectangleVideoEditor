
using System;
using System.Collections.Generic;
using System.IO;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Services;
using Xunit;

namespace RectangleVideoEditor.Tests;

public class ProjectPersistenceTests
{
    [Fact]
    public void SaveAndLoadProject_PreservesEffectParameterData()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            var effect = new TimelineEffect();

            effect.ParameterInstances["settings"] =
                new EffectParameterInstance
                {
                    InitialValues = new Dictionary<string, object?>
                    {
                        ["enabled"] = true,
                        ["label"] = "Test effect",
                        ["count"] = 42,
                        ["ratio"] = 1.25,
                        ["nested"] = new Dictionary<string, object?>
                        {
                            ["nullable"] = null,
                            ["values"] = new List<object?>
                            {
                                "hello",
                                false,
                                7
                            }
                        }
                    },
                    KeyFrames = new List<EffectParameterKeyFrame>
                    {
                        new()
                        {
                            Frame = 12,
                            State = new Dictionary<string, object?>
                            {
                                ["value"] = 3.5
                            },
                            Interpolation = EffectInterpolationMode.EaseInOut
                        }
                    }
                };

            project.TimelineEffects.Add(effect);

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            Project loadedProject =
                persistenceService.LoadProject(projectDirectory);

            Assert.NotNull(loadedProject.Paths);
            Assert.Equal(
                paths.ProjectDirectory,
                loadedProject.Paths.ProjectDirectory);

            Assert.Single(loadedProject.TimelineEffects);

            EffectParameterInstance loadedParameter =
                loadedProject.TimelineEffects[0]
                    .ParameterInstances["settings"];

            Assert.True((bool)loadedParameter.InitialValues["enabled"]!);
            Assert.Equal(
                "Test effect",
                loadedParameter.InitialValues["label"]);

            Assert.Equal(
                42L,
                loadedParameter.InitialValues["count"]);

            Assert.Equal(
                1.25,
                loadedParameter.InitialValues["ratio"]);

            var nested =
                Assert.IsType<Dictionary<string, object?>>(
                    loadedParameter.InitialValues["nested"]);

            Assert.Null(nested["nullable"]);

            var values = Assert.IsType<List<object?>>(nested["values"]);

            Assert.Equal("hello", values[0]);
            Assert.Equal(false, values[1]);
            Assert.Equal(7L, values[2]);

            Assert.Single(loadedParameter.KeyFrames);

            Assert.Equal(12, loadedParameter.KeyFrames[0].Frame);
            Assert.Equal(
                EffectInterpolationMode.EaseInOut,
                loadedParameter.KeyFrames[0].Interpolation);

            Assert.Equal(
                3.5,
                loadedParameter.KeyFrames[0].State["value"]);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoadProject_PreservesPaletteColors()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths,
                Palette = new ProjectPalette
                {
                    PaletteColors = new[]
                    {
                    new ProjectColor(17, 83, 201),
                    new ProjectColor(255, 128, 0),
                    new ProjectColor(0, 0, 0)
                }
                }
            };

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            Project loadedProject =
                persistenceService.LoadProject(projectDirectory);

            Assert.Equal(
                project.Palette.PaletteColors,
                loadedProject.Palette.PaletteColors);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }


    [Theory]
    [InlineData("#FF7655", 255, 118, 85)]
    [InlineData("FF7655", 255, 118, 85)]
    [InlineData("#000000", 0, 0, 0)]
    [InlineData("#FFFFFF", 255, 255, 255)]
    [InlineData("#00FF80", 0, 255, 128)]
    public void ProjectColor_TryParseHex_ParsesValidColors(
        string hex,
        byte red,
        byte green,
        byte blue)
    {
        bool success = ProjectColor.TryParseHex(
            hex,
            out ProjectColor color);

        Assert.True(success);
        Assert.Equal(new ProjectColor(red, green, blue), color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData("#FF765")]
    [InlineData("#FF765500")]
    public void ProjectColor_TryParseHex_RejectsInvalidColors(
        string hex)
    {
        bool success = ProjectColor.TryParseHex(
            hex,
            out _);

        Assert.False(success);
    }


    [Theory]
    [InlineData(255, 118, 85, "#FF7655")]
    [InlineData(0, 0, 0, "#000000")]
    [InlineData(255, 255, 255, "#FFFFFF")]
    [InlineData(0, 255, 128, "#00FF80")]
    [InlineData(1, 2, 3, "#010203")]
    public void ProjectColor_ToHexString_ReturnsExpectedHex(
        byte red,
        byte green,
        byte blue,
        string expected)
    {
        var color = new ProjectColor(red, green, blue);

        Assert.Equal(expected, color.ToHexString());
    }


    [Fact]
    public void SaveAndLoadProject_PreservesDrawingCommandTypes()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            var frame = new FrameData();

            frame.Commands.Add(new RectangleData
            {
                X = 10,
                Y = 20,
                Width = 50,
                Height = 30,
                ColorIndex = 2
            });

            frame.Commands.Add(new SpriteData
            {
                AssetId = Guid.NewGuid(),
                X = 100,
                Y = 120,
                SourceX = 5,
                SourceY = 6,
                Width = 32,
                Height = 32,
                Rotation = 90,
                OriginX = 0.5,
                OriginY = 0.5,
                AlphaThreshold = 100
            });

            project.Frames.Add(frame);

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            Project loadedProject =
                persistenceService.LoadProject(projectDirectory);

            Assert.Single(loadedProject.Frames);

            List<DrawCommand> commands =
                loadedProject.Frames[0].Commands;

            Assert.Equal(2, commands.Count);

            var rectangle = Assert.IsType<RectangleData>(commands[0]);

            Assert.Equal(10, rectangle.X);
            Assert.Equal(20, rectangle.Y);
            Assert.Equal(50, rectangle.Width);
            Assert.Equal(30, rectangle.Height);
            Assert.Equal(2, rectangle.ColorIndex);

            var sprite = Assert.IsType<SpriteData>(commands[1]);

            Assert.Equal(100, sprite.X);
            Assert.Equal(120, sprite.Y);
            Assert.Equal(5, sprite.SourceX);
            Assert.Equal(6, sprite.SourceY);
            Assert.Equal(32, sprite.Width);
            Assert.Equal(32, sprite.Height);
            Assert.Equal(90, sprite.Rotation);
            Assert.Equal(0.5, sprite.OriginX);
            Assert.Equal(0.5, sprite.OriginY);
            Assert.Equal(100, sprite.AlphaThreshold);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }


    [Fact]
    public void SaveAndLoadProject_PreservesAssetsAndTimelineData()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            var sprite = new SpriteAsset
            {
                Name = "Test image",
                PixelWidth = 64,
                PixelHeight = 48,
                PngData = new byte[] { 1, 2, 3, 4, 5 }
            };

            var animation = new AnimationAsset
            {
                Name = "Test animation",
                PixelWidth = 128,
                PixelHeight = 64,
                PngData = new byte[] { 6, 7, 8, 9 },
                MetadataJson = "{\"frames\": [], \"meta\": {}}"
            };

            var audio = new AudioAsset
            {
                Name = "Test audio",
                RelativePath = "Assets/Audio/test.wav",
                Duration = TimeSpan.FromSeconds(12.5)
            };

            project.SpriteAssets.Add(sprite);
            project.AnimationAssets.Add(animation);
            project.AudioAssets.Add(audio);

            var videoTrack = new TimelineTrack
            {
                Name = "Video 1",
                Type = TimelineTrackType.Video
            };

            var audioTrack = new TimelineTrack
            {
                Name = "Audio 1",
                Type = TimelineTrackType.Audio
            };

            project.Tracks.Add(videoTrack);
            project.Tracks.Add(audioTrack);

            var audioClip = new TimelineAudioClip
            {
                TrackId = audioTrack.Id,
                AudioAssetId = audio.Id,
                StartFrame = 30,
                DurationFrames = 90
            };

            project.TimelineAudioClips.Add(audioClip);

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            Project loadedProject =
                persistenceService.LoadProject(projectDirectory);

            Assert.Single(loadedProject.SpriteAssets);

            SpriteAsset loadedSprite = loadedProject.SpriteAssets[0];

            Assert.Equal(sprite.Id, loadedSprite.Id);
            Assert.Equal("Test image", loadedSprite.Name);
            Assert.Equal(64, loadedSprite.PixelWidth);
            Assert.Equal(48, loadedSprite.PixelHeight);
            Assert.Equal(sprite.PngData, loadedSprite.PngData);

            Assert.Single(loadedProject.AnimationAssets);

            AnimationAsset loadedAnimation =
                loadedProject.AnimationAssets[0];

            Assert.Equal(animation.Id, loadedAnimation.Id);
            Assert.Equal("Test animation", loadedAnimation.Name);
            Assert.Equal(128, loadedAnimation.PixelWidth);
            Assert.Equal(64, loadedAnimation.PixelHeight);
            Assert.Equal(animation.PngData, loadedAnimation.PngData);
            Assert.Equal(animation.MetadataJson, loadedAnimation.MetadataJson);

            Assert.Single(loadedProject.AudioAssets);

            AudioAsset loadedAudio = loadedProject.AudioAssets[0];

            Assert.Equal(audio.Id, loadedAudio.Id);
            Assert.Equal("Test audio", loadedAudio.Name);
            Assert.Equal("Assets/Audio/test.wav", loadedAudio.RelativePath);
            Assert.Equal(TimeSpan.FromSeconds(12.5), loadedAudio.Duration);

            Assert.Equal(2, loadedProject.Tracks.Count);

            Assert.Equal("Video 1", loadedProject.Tracks[0].Name);
            Assert.Equal(TimelineTrackType.Video, loadedProject.Tracks[0].Type);

            Assert.Equal("Audio 1", loadedProject.Tracks[1].Name);
            Assert.Equal(TimelineTrackType.Audio, loadedProject.Tracks[1].Type);

            Assert.Single(loadedProject.TimelineAudioClips);

            TimelineAudioClip loadedClip =
                loadedProject.TimelineAudioClips[0];

            Assert.Equal(audioClip.Id, loadedClip.Id);
            Assert.Equal(audioTrack.Id, loadedClip.TrackId);
            Assert.Equal(audio.Id, loadedClip.AudioAssetId);
            Assert.Equal(30, loadedClip.StartFrame);
            Assert.Equal(90, loadedClip.DurationFrames);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoadProject_PreservesTimelineEffectReferencesAndAssignments()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            Guid trackId = Guid.NewGuid();
            Guid packId = Guid.NewGuid();
            Guid imageAssetId = Guid.NewGuid();

            var track = new TimelineTrack
            {
                Id = trackId,
                Name = "Video 1",
                Type = TimelineTrackType.Video
            };

            project.Tracks.Add(track);

            var effect = new TimelineEffect
            {
                TrackId = trackId,
                PackId = packId,
                PackVersion = "1.2.3",
                EffectScriptPath = "Effects/MyEffect.lua",
                StartFrame = 45,
                DurationFrames = 120,
                Parameters = new Dictionary<string, double>
                {
                    ["legacyValue"] = 2.5
                },
                AssetAssignments = new Dictionary<string, Guid>
                {
                    ["heroImage"] = imageAssetId
                }
            };

            project.TimelineEffects.Add(effect);

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            Project loadedProject =
                persistenceService.LoadProject(projectDirectory);

            TimelineEffect loadedEffect =
                Assert.Single(loadedProject.TimelineEffects);

            Assert.Equal(effect.Id, loadedEffect.Id);
            Assert.Equal(trackId, loadedEffect.TrackId);
            Assert.Equal(packId, loadedEffect.PackId);
            Assert.Equal("1.2.3", loadedEffect.PackVersion);
            Assert.Equal("Effects/MyEffect.lua", loadedEffect.EffectScriptPath);
            Assert.Equal(45, loadedEffect.StartFrame);
            Assert.Equal(120, loadedEffect.DurationFrames);

            Assert.Equal(2.5, loadedEffect.Parameters["legacyValue"]);

            Assert.Equal(
                imageAssetId,
                loadedEffect.AssetAssignments["heroImage"]);

            Assert.Equal(trackId, loadedProject.Tracks[0].Id);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveProject_DoesNotSerializeAudioDisplayName()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            project.AudioAssets.Add(new AudioAsset
            {
                Name = "Test audio",
                RelativePath = "Assets/Audio/test.wav",
                Duration = TimeSpan.FromSeconds(12)
            });

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            string json = File.ReadAllText(paths.ProjectFilePath);

            Assert.DoesNotContain("\"DisplayName\"", json);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveProject_ExcludesRuntimeOnlyProperties()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            var paths = new ProjectPaths(projectDirectory);
            paths.CreateDirectories();

            var project = new Project
            {
                Paths = paths
            };

            project.AudioAssets.Add(new AudioAsset
            {
                Name = "Test audio",
                RelativePath = "Assets/Audio/test.wav",
                Duration = TimeSpan.FromSeconds(12.5)
            });

            var persistenceService = new ProjectPersistenceService();

            persistenceService.SaveProject(project);

            string json = File.ReadAllText(paths.ProjectFilePath);

            Assert.DoesNotContain("\"Paths\"", json);
            Assert.DoesNotContain("\"DisplayName\"", json);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }

    [Fact]
    public void LoadProject_ThrowsFileNotFoundException_WhenProjectFileDoesNotExist()
    {
        string projectDirectory = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        try
        {
            Directory.CreateDirectory(projectDirectory);

            var persistenceService = new ProjectPersistenceService();

            Assert.Throws<FileNotFoundException>(
                () => persistenceService.LoadProject(projectDirectory));
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
                Directory.Delete(projectDirectory, recursive: true);
        }
    }
}
