using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>O tamanho e o lugar do Chico na tela.</summary>
public sealed class AppearanceSectionViewModel(ISettingsManager settingsManager) : EditableSectionViewModel(settingsManager)
{
    public override string Title => "Aparência";

    public IReadOnlyList<Choice<ChicoSize>> Sizes { get; } =
    [
        new("Pequeno", ChicoSize.Small),
        new("Médio", ChicoSize.Medium),
        new("Grande", ChicoSize.Large)
    ];

    public IReadOnlyList<Choice<double>> TopOffsets { get; } =
    [
        new("Colado", 0),
        new("Perto", 8),
        new("Longe", 24)
    ];

    public ChicoSize Size
    {
        get => Current.Size;
        set => Change(Current with { Size = value });
    }

    public double TopOffset
    {
        get => Current.TopOffset;
        set => Change(Current with { TopOffset = value });
    }

    public bool CanDrag
    {
        get => Current.CanDrag;
        set => Change(Current with { CanDrag = value });
    }
}
