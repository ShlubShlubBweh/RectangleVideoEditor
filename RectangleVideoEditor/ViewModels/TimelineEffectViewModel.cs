
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;
using RectangleVideoEditor.Timeline;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display one effect on the timeline.
/// </summary>
public class TimelineEffectViewModel :
    INotifyPropertyChanged,
    ITimelineClipViewModel
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public TimelineEffect Effect { get; }

    public EffectScriptMetadata Metadata { get; }

    // Used to list a dictionnary to Avalonia so it knows exactly the type of each entry.
    public ObservableCollection<EffectParameterViewModel> Parameters
        { get; } = new();

    public string DisplayName { get; }

    public string DisplayText => DisplayName;

    public string PackVersion => Effect.PackVersion;

    public string EffectScriptPath => Effect.EffectScriptPath;

    public ObservableCollection<EffectAssetSlotViewModel> AssetSlots
        { get; } = new();


    /// <summary>
    /// Whether at least one required asset slot is unassigned.
    /// </summary>
    public bool HasMissingRequiredAssets
    {
        get
        {
            foreach (EffectAssetSlotViewModel assetSlot in AssetSlots)
            {
                if (assetSlot.Required && !assetSlot.HasAssignedAsset)
                    return true;
            }

            return false;
        }
    }

    public double Left =>
        _timelineViewport.GetContentPixelPositionForFrame(StartFrame)
            - _timelineViewport.HorizontalScrollOffsetPixels;

    public double Width =>
        _timelineViewport.GetPixelLengthForFrames(Effect.DurationFrames);

    private readonly int _framesPerSecond;

    private readonly TimelineViewportState _timelineViewport;

    public int DurationFrames
    {
        get => Effect.DurationFrames;

        set
        {
            if (value < 1 || Effect.DurationFrames == value)
                return;

            Effect.DurationFrames = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Width));
        }
    }

    public int StartFrame
    {
        get => Effect.StartFrame;

        set
        {
            if (value < 0 || Effect.StartFrame == value)
                return;

            Effect.StartFrame = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Left));
        }
    }

    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    private bool _isPrimarySelected;

    public bool IsPrimarySelected
    {
        get => _isPrimarySelected;

        set
        {
            if (_isPrimarySelected == value)
                return;

            _isPrimarySelected = value;
            OnPropertyChanged();
        }
    }

    public TimelineEffectViewModel(
        TimelineEffect effect,
        string displayName,
        int framesPerSecond,
        EffectScriptMetadata metadata,
        Project project,
        TimelineViewportState timelineViewport)
    {
        Effect = effect;
        DisplayName = displayName;
        _framesPerSecond = framesPerSecond;
        Metadata = metadata;
        _timelineViewport = timelineViewport;

        _timelineViewport.PropertyChanged +=
            OnTimelineViewportPropertyChanged;

        foreach (var parameter in Metadata.Parameters)
        {
            if (!effect.ParameterInstances.TryGetValue(
                parameter.Key,
                out EffectParameterInstance? instance))
            {
                throw new InvalidOperationException(
                    $"Missing instance for effect parameter '{parameter.Key}'."
                );
            }

            Parameters.Add(
                new EffectParameterViewModel(
                    parameter.Key,
                    parameter.Value,
                    instance
                )
            );
        }

        // Create a ViewModel for every asset slot declared by the effect.
        foreach (var assetSlot in Metadata.AssetSlots)
        {
            var availableAssets = new List<SpriteAsset>();

            if (assetSlot.Value.AssetType == "image")
            {
                // Images must not include animation assets.
                foreach (SpriteAsset asset in project.SpriteAssets)
                {
                    if (asset is not AnimationAsset)
                    {
                        availableAssets.Add(asset);
                    }
                }
            }
            else if (assetSlot.Value.AssetType == "animation")
            {
                foreach (AnimationAsset asset in project.AnimationAssets)
                {
                    availableAssets.Add(asset);
                }
            }

            var assetSlotViewModel = new EffectAssetSlotViewModel(
                Effect,
                assetSlot.Key,
                assetSlot.Value,
                availableAssets
            );

            assetSlotViewModel.PropertyChanged += OnAssetSlotPropertyChanged;

            AssetSlots.Add(assetSlotViewModel);
        }
    }

    private void OnTimelineViewportPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimelineViewportState.PixelsPerFrame))
        {
            OnPropertyChanged(nameof(Left));
            OnPropertyChanged(nameof(Width));
        }

        if (e.PropertyName == nameof(TimelineViewportState.HorizontalScrollOffsetPixels))
        {
            OnPropertyChanged(nameof(Left));
        }
    }

    private void OnAssetSlotPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EffectAssetSlotViewModel.HasAssignedAsset))
        {
            OnPropertyChanged(nameof(HasMissingRequiredAssets));
        }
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
