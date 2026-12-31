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
    private static readonly TimeSpan SmileTime = TimeSpan.FromMilliseconds(1200);

    private readonly IInactivityTimer _inactivityTimer;
    private readonly ISettingsManager _settingsManager;
    private readonly TimeProvider _time;
    private int _smiles;

    // A hora de um lembrete chegou com um painel aberto, e a pessoa ainda não viu o alerta.
    private bool _hasUnseenAlert;

    public ChicoViewModel(
        IInactivityTimer inactivityTimer,
        ISettingsManager settingsManager,
        ConfigViewModel config,
        ChatViewModel chat,
        TranslatorViewModel translator,
        ReminderViewModel newReminder,
        AlertViewModel alerts,
        SearchViewModel search,
        VoiceViewModel voice,
        TimeProvider time)
    {
        Config = config;
        Chat = chat;
        Translator = translator;
        Translator.Copied += OnTranslationCopied;
        NewReminder = newReminder;
        NewReminder.Created += OnReminderCreated;
        Alerts = alerts;
        Alerts.PropertyChanged += OnAlertsChanged;
        Alerts.Arrived += OnAlertArrived;
        Alerts.Unanswered += OnAlertUnanswered;
        Search = search;
        Search.Opened += OnAppOpened;
        Voice = voice;
        Voice.PropertyChanged += OnVoiceChanged;
        Voice.Opened += OnVoiceOpened;
        Voice.Answered += OnVoiceAnswered;
        Voice.Canceled += OnVoiceCanceled;
        _time = time;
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

    /// <summary>O conteúdo do painel do tradutor.</summary>
    public TranslatorViewModel Translator { get; }

    /// <summary>O conteúdo do painel de criar um lembrete.</summary>
    public ReminderViewModel NewReminder { get; }

    /// <summary>O conteúdo do alerta de um lembrete.</summary>
    public AlertViewModel Alerts { get; }

    /// <summary>O conteúdo da busca rápida.</summary>
    public SearchViewModel Search { get; }

    /// <summary>O pedido falado.</summary>
    public VoiceViewModel Voice { get; }

    /// <summary>As escolhas em uso, para a tela do Chico segui-las.</summary>
    public AppSettings Settings => _settingsManager.Current;

    [ObservableProperty]
    public partial AgentState State { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPanelOpen), nameof(StaysOnTop))]
    public partial WindowMode Mode { get; private set; }

    /// <summary>Verdadeiro quando o Chico é um painel, e não a pílula.</summary>
    public bool IsPanelOpen => Mode is not (WindowMode.Pill or WindowMode.Open);

    /// <summary>Um alerta fica na frente mesmo se a pessoa não quiser o Chico sempre lá.</summary>
    public bool StaysOnTop => Settings.AlwaysOnTop || Mode is WindowMode.Alert;

    /// <summary>Falso quando o Chico está escondido, só com o ícone perto do relógio.</summary>
    [ObservableProperty]
    public partial bool IsVisible { get; private set; } = true;

    public void Dispose()
    {
        Chat.PropertyChanged -= OnChatChanged;
        Translator.Copied -= OnTranslationCopied;
        NewReminder.Created -= OnReminderCreated;
        Alerts.PropertyChanged -= OnAlertsChanged;
        Alerts.Arrived -= OnAlertArrived;
        Alerts.Unanswered -= OnAlertUnanswered;
        Search.Opened -= OnAppOpened;
        Voice.PropertyChanged -= OnVoiceChanged;
        Voice.Opened -= OnVoiceOpened;
        Voice.Answered -= OnVoiceAnswered;
        Voice.Canceled -= OnVoiceCanceled;
        _inactivityTimer.Elapsed -= OnInactivityElapsed;
        _settingsManager.Changed -= OnSettingsChanged;
    }

    [RelayCommand]
    private void SetState(AgentState state)
    {
        State = state;
        UpdateInactivityTimer();
    }

    partial void OnModeChanged(WindowMode oldValue, WindowMode newValue)
    {
        // O microfone nunca fica aberto atrás de um painel que não mostra isso.
        if (IsPanelOpen && newValue is not WindowMode.Chat)
        {
            Voice.Cancel();
        }

        // Ao fechar, e não ao abrir, para a lista de apps e os ícones não ficarem na memória.
        if (oldValue is WindowMode.Search)
        {
            Search.ResetCommand.Execute(null);
        }

        // O tempo de resposta só corre com o alerta na tela.
        if (newValue is WindowMode.Alert)
        {
            Alerts.WaitForAnswerCommand.Execute(null);
        }
        else
        {
            Alerts.WaitForAnswerCommand.Cancel();
        }
    }

    /// <summary>Estica a pílula ou, com um lembrete sem resposta, reabre o alerta. Já aberto, não faz nada.</summary>
    [RelayCommand]
    private void Expand()
    {
        if (Mode is WindowMode.Pill && Alerts.Current is not null)
        {
            OpenAlert();
        }
        else if (Mode is WindowMode.Pill)
        {
            Mode = WindowMode.Open;
        }

        RegisterInteraction();
    }

    [RelayCommand]
    private void ToggleVoice()
    {
        if (Voice.IsBusy)
        {
            Voice.Cancel();
            return;
        }

        IsVisible = true;

        // Na pílula, os olhos e a largura mostram que ele está ouvindo. O chat tem o próprio microfone.
        if (Mode is not WindowMode.Chat)
        {
            Mode = WindowMode.Pill;
        }

        Voice.ListenCommand.Execute(null);
    }

    [RelayCommand]
    private void OpenChat()
    {
        // Pelo atalho, o Chico pode estar escondido, e uma janela escondida não recebe o teclado.
        IsVisible = true;
        Mode = WindowMode.Chat;
        RegisterInteraction();
    }

    /// <summary>O que o atalho faz: abre o chat ou, já aberto, recolhe o Chico.</summary>
    [RelayCommand]
    private void ToggleChat()
    {
        if (Mode is WindowMode.Chat)
        {
            Collapse();
        }
        else
        {
            OpenChat();
        }
    }

    [RelayCommand]
    private void OpenTranslator()
    {
        // Pelo atalho, o Chico pode estar escondido, e uma janela escondida não recebe o teclado.
        IsVisible = true;
        Mode = WindowMode.Translator;
        RegisterInteraction();
    }

    /// <summary>O que o atalho faz: abre o tradutor ou, já aberto, recolhe o Chico.</summary>
    [RelayCommand]
    private void ToggleTranslator()
    {
        if (Mode is WindowMode.Translator)
        {
            Collapse();
        }
        else
        {
            OpenTranslator();
        }
    }

    /// <summary>O que o atalho faz: abre a criação de lembrete ou, já aberta, recolhe o Chico.</summary>
    [RelayCommand]
    private void ToggleReminder()
    {
        if (Mode is WindowMode.Reminder)
        {
            Collapse();
            return;
        }

        IsVisible = true;
        NewReminder.RefreshListCommand.Execute(null);
        Mode = WindowMode.Reminder;
        RegisterInteraction();
    }

    /// <summary>O que o atalho faz: abre a busca rápida ou, já aberta, recolhe o Chico.</summary>
    [RelayCommand]
    private void ToggleSearch()
    {
        if (Mode is WindowMode.Search)
        {
            Collapse();
            return;
        }

        IsVisible = true;
        Mode = WindowMode.Search;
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

    /// <summary>O que o atalho faz: abre as configurações ou, já abertas, recolhe o Chico.</summary>
    [RelayCommand]
    private void ToggleConfig()
    {
        if (Mode is WindowMode.Config)
        {
            Collapse();
        }
        else
        {
            OpenConfig();
        }
    }

    [RelayCommand]
    private void Collapse()
    {
        // O alerta esperava este painel fechar.
        if (_hasUnseenAlert)
        {
            OpenAlert();
            return;
        }

        Mode = WindowMode.Pill;
        RegisterInteraction();
    }

    /// <summary>
    /// O que o Esc faz: desiste do pedido falado, volta da escolha de um app para os favoritos ou, no resto, recolhe o Chico.
    /// </summary>
    [RelayCommand]
    private void GoBack()
    {
        if (Voice.IsBusy)
        {
            Voice.Cancel();
        }
        else if (Mode is WindowMode.Search && Search.IsAdding)
        {
            Search.ResetCommand.Execute(null);
        }
        else
        {
            Collapse();
        }
    }

    /// <summary>Um clique fora recolhe os botões e a busca, em que nada se perde. Os outros painéis continuam.</summary>
    [RelayCommand]
    private void ClickOutside()
    {
        if (Mode is WindowMode.Open || (Mode is WindowMode.Search && !Search.IsPickingFile))
        {
            Collapse();
        }
    }

    [RelayCommand]
    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            Voice.Cancel();

            // Recolhe antes, para voltar como pílula. Um alerta que a pessoa ainda não viu aparece primeiro.
            Collapse();
            IsVisible = Mode is WindowMode.Alert;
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
            SetState(RestingState());
        }
    }

    private void OnVoiceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(VoiceViewModel.IsListening) or nameof(VoiceViewModel.IsThinking))
        {
            SetState(RestingState());
        }
    }

    private async void OnVoiceOpened(object? sender, EventArgs e)
    {
        if (!OpenWaitingAlert())
        {
            await SmileAsync();
        }
    }

    private void OnVoiceAnswered(object? sender, VoiceAnswer answer)
    {
        IsVisible = true;
        Search.ShowAnswer(answer);
        Mode = WindowMode.Search;
        RegisterInteraction();
    }

    private void OnVoiceCanceled(object? sender, EventArgs e) => OpenWaitingAlert();

    /// <summary>Abre o alerta que chegou enquanto a pessoa falava. Com um painel aberto, ele espera o painel fechar.</summary>
    private bool OpenWaitingAlert()
    {
        if (!_hasUnseenAlert || IsPanelOpen)
        {
            return false;
        }

        OpenAlert();
        return true;
    }

    /// <summary>
    /// Como os olhos ficam quando nada passageiro acontece. O microfone aberto vem primeiro, para nunca passar
    /// despercebido, e depois o lembrete sem resposta.
    /// </summary>
    private AgentState RestingState()
    {
        if (Voice.IsListening)
        {
            return AgentState.Listening;
        }

        if (Voice.IsThinking)
        {
            return AgentState.Thinking;
        }

        if (Alerts.Current is not null)
        {
            return AgentState.Alert;
        }

        return Chat.IsThinking ? AgentState.Thinking : AgentState.Idle;
    }

    private void OnAlertsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not nameof(AlertViewModel.Current))
        {
            return;
        }

        SetState(RestingState());

        if (Mode is WindowMode.Alert)
        {
            if (Alerts.Current is null)
            {
                Collapse();
            }
            else
            {
                // O próximo da fila tem o próprio tempo.
                Alerts.WaitForAnswerCommand.Execute(null);
            }
        }
    }

    private void OnAlertArrived(object? sender, EventArgs e)
    {
        if (!IsPanelOpen && !Voice.IsBusy)
        {
            OpenAlert();
        }
        else if (Mode is not WindowMode.Alert)
        {
            _hasUnseenAlert = true;
        }
    }

    // O app aberto pode já ter tomado a frente, o que também recolhe o Chico.
    private void OnAppOpened(object? sender, EventArgs e)
    {
        if (Mode is WindowMode.Search)
        {
            Collapse();
        }
    }

    private void OnAlertUnanswered(object? sender, EventArgs e) => Collapse();

    private void OpenAlert()
    {
        _hasUnseenAlert = false;
        IsVisible = true;
        Mode = WindowMode.Alert;
        SetState(AgentState.Alert);
    }

    private async void OnReminderCreated(object? sender, EventArgs e)
    {
        Collapse();

        // Se um alerta esperava a vez, os olhos são dele.
        if (Mode is not WindowMode.Alert)
        {
            await SmileAsync();
        }
    }

    private async void OnTranslationCopied(object? sender, EventArgs e) => await SmileAsync();

    private async Task SmileAsync()
    {
        int smile = ++_smiles;
        SetState(AgentState.Happy);
        await Task.Delay(SmileTime, _time);

        // Outro motivo para sorrir estende o sorriso, e outro estado pode ter chegado no meio.
        if (smile == _smiles && State is AgentState.Happy)
        {
            SetState(RestingState());
        }
    }

    private void OnInactivityElapsed(object? sender, EventArgs e) => SetState(AgentState.Sleeping);

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(StaysOnTop));
        UpdateInactivityTimer();
    }

    private void UpdateInactivityTimer()
    {
        int minutes = Settings.SleepAfterMinutes;

        // Fora da pílula, ouvindo ou pensando, ele está em uso. Em alerta, espera a pessoa. Escondido ou dormindo, não há o que contar. Zero é nunca.
        bool shouldCount = IsVisible
            && Mode is WindowMode.Pill
            && State is not (AgentState.Sleeping or AgentState.Listening or AgentState.Thinking or AgentState.Alert)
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
