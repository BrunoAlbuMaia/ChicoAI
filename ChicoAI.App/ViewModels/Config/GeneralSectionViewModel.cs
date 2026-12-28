using System.Reflection;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>O programa como um todo.</summary>
public sealed partial class GeneralSectionViewModel(
    ISettingsManager settingsManager,
    IWindowsStartup startup) : EditableSectionViewModel(settingsManager)
{
    public override string Title => "Geral";

    public string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";

    public bool AlwaysOnTop
    {
        get => Current.AlwaysOnTop;
        set => Change(Current with { AlwaysOnTop = value });
    }

    /// <summary>Fica guardado no próprio Windows, e não no arquivo de configurações.</summary>
    public bool StartWithWindows
    {
        get => startup.IsEnabled;
        set
        {
            // Se o Windows recusar, a tela relê o valor e a chave volta sozinha.
            startup.SetEnabled(value);
            OnPropertyChanged();
        }
    }

    [RelayCommand]
    private void RestoreDefaults()
    {
        Change(new AppSettings());
        StartWithWindows = false;
    }
}
