
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display and edit one effect asset slot.
/// </summary>
public class EffectAssetSlotViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly TimelineEffect _effect;

    /// <summary>
    /// Identifier used by the Lua effect script.
    /// </summary>
    public string SlotId { get; }

    /// <summary>
    /// Human-readable name displayed by the editor.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Type of asset accepted by this slot.
    /// </summary>
    public string AssetType { get; }

    /// <summary>
    /// Whether this slot must be assigned for the effect to execute.
    /// </summary>
    public bool Required { get; }

    /// <summary>
    /// Human-readable indication of whether this slot is required.
    /// </summary>
    public string RequirementText =>
        Required ? "Required" : "Optional";

    /// <summary>
    /// Assets that can be assigned to this slot.
    /// </summary>
    public ObservableCollection<SpriteAsset> AvailableAssets { get; } = new();

    private SpriteAsset? _selectedAsset;

    /// <summary>
    /// Asset currently assigned to this slot.
    /// </summary>
    public SpriteAsset? SelectedAsset
    {
        get => _selectedAsset;

        set
        {
            if (_selectedAsset == value)
                return;

            _selectedAsset = value;

            // Update the effect's stored asset assignment.
            if (value == null)
            {
                _effect.AssetAssignments.Remove(SlotId);
            }
            else
            {
                _effect.AssetAssignments[SlotId] = value.Id;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(HasAssignedAsset));
            OnPropertyChanged(nameof(AssignmentText));
        }
    }

    /// <summary>
    /// Whether this slot currently has an assigned asset.
    /// </summary>
    public bool HasAssignedAsset => SelectedAsset != null;

    /// <summary>
    /// Human-readable indication of whether an asset is assigned.
    /// </summary>
    public string AssignmentText =>
        HasAssignedAsset ? "Assigned" : "Not assigned";

    /// <summary>
    /// Adds an asset to this slot's available choices if its type is compatible.
    /// </summary>
    public void AddAvailableAsset(SpriteAsset asset)
    {
        // Check whether the asset matches this slot's type.
        if (AssetType == "animation" && asset is not AnimationAsset)
            return;

        if (AssetType == "image" && asset is AnimationAsset)
            return;

        // Avoid adding the same asset more than once.
        foreach (SpriteAsset existingAsset in AvailableAssets)
        {
            if (existingAsset.Id == asset.Id)
                return;
        }

        AvailableAssets.Add(asset);
    }

    public EffectAssetSlotViewModel(
        TimelineEffect effect,
        string slotId,
        EffectAssetSlotMetadata metadata,
        IEnumerable<SpriteAsset> availableAssets)
    {
        _effect = effect;

        SlotId = slotId;
        DisplayName = metadata.DisplayName;
        AssetType = metadata.AssetType;
        Required = metadata.Required;

        foreach (SpriteAsset asset in availableAssets)
        {
            AvailableAssets.Add(asset);
        }

        // Restore the existing assignment without modifying the project data.
        if (effect.AssetAssignments.TryGetValue(
            SlotId,
            out Guid assignedAssetId))
        {
            foreach (SpriteAsset asset in AvailableAssets)
            {
                if (asset.Id == assignedAssetId)
                {
                    _selectedAsset = asset;
                    break;
                }
            }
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
