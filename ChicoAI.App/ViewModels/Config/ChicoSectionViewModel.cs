using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Os hábitos do Chico.</summary>
public sealed class ChicoSectionViewModel(ISettingsManager settingsManager) : EditableSectionViewModel(settingsManager)
{
    public override string Title => "Chico";

    public IReadOnlyList<Choice<int>> SleepDelays { get; } =
    [
        new("Nunca", 0),
        new("1 min", 1),
        new("2 min", 2),
        new("5 min", 5),
        new("10 min", 10)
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
}
