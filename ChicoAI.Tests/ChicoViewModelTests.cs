using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class ChicoViewModelTests
{
    [Fact]
    public void OnStart_UsesDefaultTimeout()
    {
        var (chico, inactivityTimer, _) = Create();

        Assert.Equal(1, inactivityTimer.RestartCount);
        Assert.Equal(TimeSpan.FromMinutes(2), inactivityTimer.LastTimeout);
        Assert.False(inactivityTimer.IsStopped);
        Assert.Equal(AgentState.Idle, chico.State);
    }

    [Fact]
    public void Elapsed_PutsToSleepAndStopsTimer()
    {
        var (chico, inactivityTimer, _) = Create();

        inactivityTimer.RaiseElapsed();

        Assert.Equal(AgentState.Sleeping, chico.State);
        Assert.True(inactivityTimer.IsStopped);
    }

    [Fact]
    public void RegisterInteraction_WakesUpAndRestartsTimer()
    {
        var (chico, inactivityTimer, _) = Create();
        inactivityTimer.RaiseElapsed();

        chico.RegisterInteractionCommand.Execute(null);

        Assert.Equal(AgentState.Idle, chico.State);
        Assert.False(inactivityTimer.IsStopped);
        Assert.Equal(TimeSpan.FromMinutes(2), inactivityTimer.LastTimeout);
    }

    [Fact]
    public void Expanding_StopsTimer_AndCollapsingRestartsIt()
    {
        var (chico, inactivityTimer, _) = Create();

        chico.ExpandCommand.Execute(null);

        Assert.Equal(WindowMode.Open, chico.Mode);
        Assert.True(inactivityTimer.IsStopped);

        chico.CollapseCommand.Execute(null);

        Assert.Equal(WindowMode.Pill, chico.Mode);
        Assert.False(inactivityTimer.IsStopped);
    }

    [Fact]
    public void NeverSleep_StopsTimer()
    {
        var (_, inactivityTimer, settingsManager) = Create();

        settingsManager.Change(settingsManager.Current with { SleepAfterMinutes = 0 });

        Assert.True(inactivityTimer.IsStopped);
    }

    [Fact]
    public void OpenConfig_SelectsFirstSectionAndStopsTimer()
    {
        var (chico, inactivityTimer, _) = Create();
        chico.Config.SelectedSection = chico.Config.Sections[1];

        chico.OpenConfigCommand.Execute(null);

        Assert.Equal(WindowMode.Config, chico.Mode);
        Assert.Same(chico.Config.Sections[0], chico.Config.SelectedSection);
        Assert.True(inactivityTimer.IsStopped);
    }

    [Fact]
    public void ChangingSettings_NotifiesSettings()
    {
        var (chico, _, settingsManager) = Create();
        bool notified = false;
        chico.PropertyChanged += (_, e) =>
            notified |= e.PropertyName == nameof(ChicoViewModel.Settings);

        settingsManager.Change(settingsManager.Current with { Blink = false });

        Assert.True(notified);
    }

    [Fact]
    public void Dispose_StopsListeningToTimerAndSettings()
    {
        var (chico, inactivityTimer, settingsManager) = Create();
        chico.Dispose();
        bool notified = false;
        chico.PropertyChanged += (_, e) =>
            notified |= e.PropertyName == nameof(ChicoViewModel.Settings);

        inactivityTimer.RaiseElapsed();
        settingsManager.Change(settingsManager.Current with { Blink = false });

        Assert.Equal(AgentState.Idle, chico.State);
        Assert.False(notified);
    }

    [Fact]
    public void Expand_WhenAlreadyOpen_StaysOpen()
    {
        var (chico, _, _) = Create();

        chico.ExpandCommand.Execute(null);
        chico.ExpandCommand.Execute(null);

        Assert.Equal(WindowMode.Open, chico.Mode);
    }

    [Fact]
    public void ToggleMicrophone_OnlyMutesAndUnmutes()
    {
        var (chico, _, _) = Create();
        chico.ExpandCommand.Execute(null);

        Assert.True(chico.IsMicrophoneMuted);
        chico.ToggleMicrophoneCommand.Execute(null);

        Assert.False(chico.IsMicrophoneMuted);
        Assert.Equal(WindowMode.Open, chico.Mode);

        chico.ToggleMicrophoneCommand.Execute(null);
        Assert.True(chico.IsMicrophoneMuted);
    }

    [Fact]
    public async Task ChatReply_MakesChicoThink_AndKeepsHimAwake()
    {
        var chatService = new ControlledChatService();
        var (chico, inactivityTimer, _) = Create(chatService);
        chico.Chat.Draft = "Oi";

        Task sending = chico.Chat.SendCommand.ExecuteAsync(null);

        Assert.Equal(AgentState.Thinking, chico.State);
        Assert.True(inactivityTimer.IsStopped);

        chatService.Finish("Olá");
        await sending;

        Assert.Equal(AgentState.Idle, chico.State);
        Assert.False(inactivityTimer.IsStopped);
    }

    [Fact]
    public void ChatAndConfigShortcuts_ShowTheHiddenChico_AndCloseOnTheSecondPress()
    {
        var (chico, _, _) = Create();
        chico.ToggleVisibilityCommand.Execute(null);

        chico.ToggleChatCommand.Execute(null);
        Assert.True(chico.IsVisible);
        Assert.Equal(WindowMode.Chat, chico.Mode);

        chico.ToggleConfigCommand.Execute(null);
        Assert.Equal(WindowMode.Config, chico.Mode);

        chico.ToggleConfigCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);

        chico.ToggleChatCommand.Execute(null);
        chico.ToggleChatCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);
    }

    [Fact]
    public void OpenChat_StopsTimer()
    {
        var (chico, inactivityTimer, _) = Create();

        chico.OpenChatCommand.Execute(null);

        Assert.Equal(WindowMode.Chat, chico.Mode);
        Assert.True(inactivityTimer.IsStopped);
    }

    [Fact]
    public void OpenTranslator_StopsTimer_AndCollapseClosesIt()
    {
        var (chico, inactivityTimer, _) = Create();

        chico.OpenTranslatorCommand.Execute(null);

        Assert.Equal(WindowMode.Translator, chico.Mode);
        Assert.True(inactivityTimer.IsStopped);

        chico.CollapseCommand.Execute(null);

        Assert.Equal(WindowMode.Pill, chico.Mode);
        Assert.False(inactivityTimer.IsStopped);
    }

    [Fact]
    public async Task CopyingTranslation_MakesChicoSmileForAMoment()
    {
        var time = new ManualTimeProvider();
        var translatorService = new ControlledTranslatorService();
        var (chico, _, _) = Create(translatorService: translatorService, timeProvider: time);
        chico.Translator.Draft = "Oi";
        Task translating = chico.Translator.TranslateCommand.ExecuteAsync(null);
        translatorService.Requests[0].Reply.SetResult(new Translation("Hi", Language.Portuguese, Language.English));
        await translating;

        chico.Translator.CopyCommand.Execute(null);

        Assert.Equal(AgentState.Happy, chico.State);

        time.Advance(TimeSpan.FromSeconds(2));
        Assert.True(SpinWait.SpinUntil(() => chico.State is AgentState.Idle, TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void ToggleTranslator_ShowsHiddenChico_AndClosesWhenOpen()
    {
        var (chico, _, _) = Create();
        chico.ToggleVisibilityCommand.Execute(null);

        chico.ToggleTranslatorCommand.Execute(null);

        Assert.True(chico.IsVisible);
        Assert.Equal(WindowMode.Translator, chico.Mode);

        chico.ToggleTranslatorCommand.Execute(null);

        Assert.True(chico.IsVisible);
        Assert.Equal(WindowMode.Pill, chico.Mode);
    }

    [Fact]
    public void ClickOutside_ClosesOnlyTheOptions()
    {
        var (chico, _, _) = Create();
        chico.ExpandCommand.Execute(null);

        chico.ClickOutsideCommand.Execute(null);

        Assert.Equal(WindowMode.Pill, chico.Mode);

        chico.OpenChatCommand.Execute(null);
        chico.ClickOutsideCommand.Execute(null);
        Assert.Equal(WindowMode.Chat, chico.Mode);

        chico.OpenTranslatorCommand.Execute(null);
        chico.ClickOutsideCommand.Execute(null);
        Assert.Equal(WindowMode.Translator, chico.Mode);

        chico.OpenConfigCommand.Execute(null);
        chico.ClickOutsideCommand.Execute(null);
        Assert.Equal(WindowMode.Config, chico.Mode);
    }

    [Fact]
    public async Task Search_ClosesWhenAnAppOpens_OrWithAClickOutside()
    {
        var apps = new FakeApps { Saved = [FakeApps.App("Word")] };
        var (chico, _, _) = Create(apps: apps);
        chico.ToggleVisibilityCommand.Execute(null);

        chico.ToggleSearchCommand.Execute(null);
        Assert.True(chico.IsVisible);
        Assert.Equal(WindowMode.Search, chico.Mode);

        await chico.Search.ActivateSelectedCommand.ExecuteAsync(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);

        chico.ToggleSearchCommand.Execute(null);
        chico.ClickOutsideCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);

        chico.ToggleSearchCommand.Execute(null);
        chico.ToggleSearchCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);
    }

    [Fact]
    public void GoBack_LeavesAddingFirst_ThenCloses()
    {
        var (chico, _, _) = Create();
        chico.ToggleSearchCommand.Execute(null);
        // Sem contexto, o teste não espera a lista de apps, que aqui nunca chega.
        SynchronizationContext.SetSynchronizationContext(null);
        chico.Search.StartAddingCommand.Execute(null);

        chico.GoBackCommand.Execute(null);
        Assert.Equal(WindowMode.Search, chico.Mode);
        Assert.False(chico.Search.IsAdding);

        chico.GoBackCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, chico.Mode);
    }

    [Fact]
    public void Search_StaysOpenWhilePickingAFile_AndStartsCleanNextTime()
    {
        var apps = new FakeApps { Saved = [FakeApps.App("Word")] };
        var (chico, _, _) = Create(apps: apps);
        chico.ToggleSearchCommand.Execute(null);
        apps.Pick = () =>
        {
            chico.ClickOutsideCommand.Execute(null);
            return null;
        };

        chico.Search.PickFileCommand.Execute(null);
        Assert.Equal(WindowMode.Search, chico.Mode);

        chico.Search.Query = "wo";
        chico.CollapseCommand.Execute(null);
        chico.ToggleSearchCommand.Execute(null);
        Assert.Empty(chico.Search.Query);
    }

    private static (ChicoViewModel Chico, FakeInactivityTimer Timer, SettingsManager SettingsManager) Create(
        IChatService? chatService = null,
        ITranslatorService? translatorService = null,
        TimeProvider? timeProvider = null,
        FakeApps? apps = null)
    {
        TimeProvider time = timeProvider ?? new ManualTimeProvider();
        var settingsManager = new SettingsManager(new FakeStorage());
        var inactivityTimer = new FakeInactivityTimer();
        var reminders = new FakeReminderService();
        var config = new ConfigViewModel(
            [new ChicoSectionViewModel(settingsManager), new ShortcutsSectionViewModel()],
            settingsManager);
        var chico = new ChicoViewModel(
            inactivityTimer,
            settingsManager,
            config,
            new ChatViewModel(chatService ?? new ControlledChatService()),
            new TranslatorViewModel(translatorService ?? new ControlledTranslatorService(), new FakeClipboard(), time),
            new ReminderViewModel(reminders, time),
            new AlertViewModel(reminders, new FakeReminderSound(), settingsManager, time),
            (apps ?? new FakeApps()).CreateSearch(),
            time);

        return (chico, inactivityTimer, settingsManager);
    }

    private sealed class FakeInactivityTimer : IInactivityTimer
    {
        public event EventHandler? Elapsed;

        public int RestartCount { get; private set; }

        public TimeSpan? LastTimeout { get; private set; }

        public bool IsStopped { get; private set; } = true;

        public void Restart(TimeSpan timeout)
        {
            RestartCount++;
            LastTimeout = timeout;
            IsStopped = false;
        }

        public void Stop() => IsStopped = true;

        public void RaiseElapsed() => Elapsed?.Invoke(this, EventArgs.Empty);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
