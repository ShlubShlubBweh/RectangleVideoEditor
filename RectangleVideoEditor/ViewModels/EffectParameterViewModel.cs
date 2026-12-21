
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.ViewModels;

/// <summary>
/// Provides the data needed to display and edit one effect parameter.
/// </summary>
public class EffectParameterViewModel
{
    public string Id { get; }

    public EffectParameterMetadata Metadata { get; }

    public EffectParameterInstance Instance { get; }

    public EffectParameterViewModel(
        string id,
        EffectParameterMetadata metadata,
        EffectParameterInstance instance)
    {
        Id = id;
        Metadata = metadata;
        Instance = instance;
    }
}
