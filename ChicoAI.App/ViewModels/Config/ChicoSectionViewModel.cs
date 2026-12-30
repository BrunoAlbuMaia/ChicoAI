using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Os hábitos do Chico, o tamanho e o lugar dele na tela.</summary>
public sealed class ChicoSectionViewModel(ISettingsManager settingsManager) : EditableSectionViewModel(settingsManager)
{
    public override string Title => "Chico";

    public override string Icon => "\uE76E";

    public IReadOnlyList<Choice<int>> SleepDelays { get; } =
    [
        new("Nunca", 0),
        new("1 min", 1),
        new("2 min", 2),
        new("5 min", 5),
        new("10 min", 10)
    ];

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

    public int SleepAfterMinutes
    {
        get => Current.SleepAfterMinutes;
        set => Change(Current with { SleepAfterMinutes = value });
    }

    public bool Blink
    {
        get => Current.Blink;
        set => Change(Current with { Blink = value });
    }

    public bool FollowMouse
    {
        get => Current.FollowMouse;
        set => Change(Current with { FollowMouse = value });
    }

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
