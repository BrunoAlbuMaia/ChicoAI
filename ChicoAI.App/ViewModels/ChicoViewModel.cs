using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda o estado da tela do Chico e os comandos que o alteram.</summary>
public sealed partial class ChicoViewModel : ObservableObject, IDisposable
{
    private readonly IInactivityTimer _inactivityTimer;
    private readonly ISettingsManager _settingsManager;

    public ChicoViewModel(
        IInactivityTimer inactivityTimer,
        ISettingsManager settingsManager,
        ConfigViewModel config)
    {
        Config = config;
        _settingsManager = settingsManager;
        _settingsManager.Changed += OnSettingsChanged;
        _inactivityTimer = inactivityTimer;
        _inactivityTimer.Elapsed += OnInactivityElapsed;
        UpdateInactivityTimer();
    }

    /// <summary>O conteúdo do painel de configurações.</summary>
    public ConfigViewModel Config { get; }

    /// <summary>As escolhas em uso, para a tela do Chico segui-las.</summary>
    public AppSettings Settings => _settingsManager.Current;

    [ObservableProperty]
    public partial AgentState State { get; private set; }

    [ObservableProperty]
    public partial WindowMode Mode { get; private set; }

    /// <summary>Falso quando o Chico está escondido, só com o ícone perto do relógio.</summary>
    [ObservableProperty]
    public partial bool IsVisible { get; private set; } = true;

    /// <summary>Só a escolha mostrada na tela: nesta fase, nada acessa o microfone.</summary>
    [ObservableProperty]
    public partial bool IsMicrophoneMuted { get; private set; } = true;

    public void Dispose()
    {
        _inactivityTimer.Elapsed -= OnInactivityElapsed;
        _settingsManager.Changed -= OnSettingsChanged;
    }

    [RelayCommand]
    private void SetState(AgentState state)
    {
        State = state;
        UpdateInactivityTimer();
    }

    [RelayCommand]
    private void ToggleExpansion()
    {
        Mode = Mode is WindowMode.Pill ? WindowMode.Open : WindowMode.Pill;
        RegisterInteraction();
    }

    [RelayCommand]
    private void OpenConfig()
    {
        // Aparece antes de abrir, porque uma janela escondida não recebe o teclado.
        IsVisible = true;
        Config.SelectFirst();
        Mode = WindowMode.Config;
        RegisterInteraction();
    }

    [RelayCommand]
    private void Collapse()
    {
        Mode = WindowMode.Pill;
        RegisterInteraction();
    }

    [RelayCommand]
    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            // Recolhe antes, para voltar como pílula.
            Mode = WindowMode.Pill;
            IsVisible = false;
            UpdateInactivityTimer();
        }
        else
        {
            Show();
        }
    }

    [RelayCommand]
    private void Show()
    {
        IsVisible = true;
        RegisterInteraction();
    }

    [RelayCommand]
    private void ToggleMicrophone() => IsMicrophoneMuted = !IsMicrophoneMuted;

    /// <summary>Acorda o Chico, se estiver dormindo, e recomeça a contagem até o sono.</summary>
    [RelayCommand]
    private void RegisterInteraction()
    {
        if (State is AgentState.Sleeping)
        {
            State = AgentState.Idle;
        }

        UpdateInactivityTimer();
    }

    private void OnInactivityElapsed(object? sender, EventArgs e) => SetState(AgentState.Sleeping);

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(Settings));
        UpdateInactivityTimer();
    }

    private void UpdateInactivityTimer()
    {
        int minutes = Settings.SleepAfterMinutes;

        // Aberto ou em configuração, ele está em uso. Escondido ou dormindo, não há o que contar. Zero é nunca.
        bool shouldCount = IsVisible
            && Mode is WindowMode.Pill
            && State is not AgentState.Sleeping
            && minutes > 0;

        if (!shouldCount)
        {
            _inactivityTimer.Stop();
        }
        else
        {
            _inactivityTimer.Restart(TimeSpan.FromMinutes(minutes));
        }
    }
}
