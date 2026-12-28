using System.ComponentModel;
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
        ConfigViewModel config,
        ChatViewModel chat)
    {
        Config = config;
        Chat = chat;
        Chat.PropertyChanged += OnChatChanged;
        _settingsManager = settingsManager;
        _settingsManager.Changed += OnSettingsChanged;
        _inactivityTimer = inactivityTimer;
        _inactivityTimer.Elapsed += OnInactivityElapsed;
        UpdateInactivityTimer();
    }

    /// <summary>O conteúdo do painel de configurações.</summary>
    public ConfigViewModel Config { get; }

    /// <summary>O conteúdo do painel de chat.</summary>
    public ChatViewModel Chat { get; }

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
        Chat.PropertyChanged -= OnChatChanged;
        _inactivityTimer.Elapsed -= OnInactivityElapsed;
        _settingsManager.Changed -= OnSettingsChanged;
    }

    [RelayCommand]
    private void SetState(AgentState state)
    {
        State = state;
        UpdateInactivityTimer();
    }

    /// <summary>Estica a pílula. Já aberto, não faz nada: quem recolhe são os olhos.</summary>
    [RelayCommand]
    private void Expand()
    {
        if (Mode is WindowMode.Pill)
        {
            Mode = WindowMode.Open;
        }

        RegisterInteraction();
    }

    [RelayCommand]
    private void ToggleMicrophone()
    {
        IsMicrophoneMuted = !IsMicrophoneMuted;
        RegisterInteraction();
    }

    [RelayCommand]
    private void OpenChat()
    {
        Mode = WindowMode.Chat;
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

    /// <summary>Um clique fora só recolhe os botões. O chat e as configurações continuam.</summary>
    [RelayCommand]
    private void ClickOutside()
    {
        if (Mode is WindowMode.Open)
        {
            Collapse();
        }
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

    // Os olhos pensam mesmo com o chat fechado, para a pessoa saber que a resposta vem.
    private void OnChatChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChatViewModel.IsThinking))
        {
            SetState(Chat.IsThinking ? AgentState.Thinking : AgentState.Idle);
        }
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

        // Fora da pílula ou pensando, ele está em uso. Escondido ou dormindo, não há o que contar. Zero é nunca.
        bool shouldCount = IsVisible
            && Mode is WindowMode.Pill
            && State is not (AgentState.Sleeping or AgentState.Thinking)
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
