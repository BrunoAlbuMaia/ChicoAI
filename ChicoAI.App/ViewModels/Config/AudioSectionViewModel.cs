using ChicoAI.App.Services;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>O que o Chico toca e o que ele ouve. Ouvir chega na fase de voz.</summary>
public sealed class AudioSectionViewModel(ISettingsManager settingsManager) : EditableSectionViewModel(settingsManager)
{
    public override string Title => "Áudio";

    public bool ReminderSound
    {
        get => Current.ReminderSound;
        set => Change(Current with { ReminderSound = value });
    }
}
