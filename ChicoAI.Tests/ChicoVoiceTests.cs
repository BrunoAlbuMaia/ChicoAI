using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

/// <summary>Como o Chico reage à voz: os olhos, o app que abre e o painel com as opções.</summary>
public sealed class ChicoVoiceTests : IDisposable
{
    private static readonly AppEntry Spotify = FakeApps.App("Spotify");
    private static readonly AppEntry Code = FakeApps.App("Visual Studio Code");
    private static readonly AppEntry Insiders = FakeApps.App("Visual Studio Insiders");

    private readonly ScreenThread _screen = new();
    private readonly ManualTimeProvider _time = new();
    private readonly ControlledVoiceListener _listener = new();
    private readonly FakeApps _apps = new();
    private readonly FakeReminderService _reminders = new();
    private readonly InactivityTimer _inactivityTimer = new();
    private readonly ChicoViewModel _chico;

    public ChicoVoiceTests()
    {
        var settings = new SettingsManager(new MemoryStorage());
        _chico = new ChicoViewModel(
            _inactivityTimer,
            settings,
            new ConfigViewModel([new ShortcutsSectionViewModel()], settings),
            new ChatViewModel(new ControlledChatService()),
            new TranslatorViewModel(new ControlledTranslatorService(), new FakeClipboard(), _time),
            new ReminderViewModel(_reminders, _time),
            new AlertViewModel(_reminders, new FakeReminderSound(), settings, _time),
            _apps.CreateSearch(),
            new VoiceViewModel(_listener, _apps, _time),
            new SelectionViewModel(new FakeSelectedText(), new ControlledTranslatorService()),
            _time);
    }

    public void Dispose()
    {
        _chico.Dispose();
        _inactivityTimer.Dispose();
    }

    [Fact]
    public void AskingForAnApp_GoesFromListeningToThinkingToHappy()
    {
        Toggle();
        Assert.Equal(AgentState.Listening, _chico.State);
        Assert.True(_chico.Voice.IsListening);

        _listener.StopListening();
        Assert.Equal(AgentState.Thinking, _chico.State);
        Assert.False(_chico.Voice.IsListening);

        _listener.Finish(VoiceOutcome.Certain, "Abre o Spotify.", Spotify);
        WaitFor(() => _apps.Opened.Count > 0);
        Assert.Equal([Spotify], _apps.Opened);
        Assert.Equal(AgentState.Thinking, _chico.State);

        _time.Advance(VoiceViewModel.ShortestThinking);
        WaitFor(() => _chico.State is AgentState.Happy);
        Assert.Equal(WindowMode.Pill, _chico.Mode);

        _time.Advance(TimeSpan.FromSeconds(2));
        WaitFor(() => _chico.State is AgentState.Idle);
    }

    [Fact]
    public void Toggle_WhenHidden_ShowsTheChico()
    {
        _chico.ToggleVisibilityCommand.Execute(null);

        Toggle();

        Assert.True(_chico.IsVisible);
        Assert.Equal(AgentState.Listening, _chico.State);
        Toggle();
    }

    [Theory]
    [InlineData("alt+v")]
    [InlineData("esc")]
    [InlineData("esconder")]
    [InlineData("outro painel")]
    public void GivingUp_ClosesTheMicrophone(string how)
    {
        Toggle();

        (how switch
        {
            "alt+v" => _chico.ToggleVoiceCommand,
            "esc" => _chico.GoBackCommand,
            "esconder" => _chico.ToggleVisibilityCommand,
            _ => _chico.ToggleTranslatorCommand
        }).Execute(null);

        WaitFor(() => !_chico.Voice.IsBusy);
        Assert.False(_chico.Voice.IsListening);
        Assert.Equal(AgentState.Idle, _chico.State);
        Assert.Empty(_apps.Opened);
        Assert.Equal(1, _listener.ListenCount);
        Assert.Equal(how is "outro painel" ? WindowMode.Translator : WindowMode.Pill, _chico.Mode);
    }

    [Fact]
    public void Doubt_OffersTheApps_AndChoosingOpens()
    {
        Answer(VoiceOutcome.Unsure, "Abre o Visual Studio.", Code, Insiders);

        Assert.Equal(WindowMode.Search, _chico.Mode);
        Assert.Equal(AgentState.Idle, _chico.State);
        Assert.Equal(["Visual Studio Code", "Visual Studio Insiders"], ShownNames());
        Assert.Contains("Abre o Visual Studio.", _chico.Search.Message);
        Assert.Empty(_apps.Opened);

        _chico.Search.MoveCommand.Execute(SearchViewModel.Right);
        _chico.Search.ActivateSelectedCommand.Execute(null);

        Assert.Equal([Insiders], _apps.Opened);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
    }

    [Theory]
    [InlineData(VoiceOutcome.Unsure)]
    [InlineData(VoiceOutcome.NotARequest)]
    [InlineData(VoiceOutcome.NothingHeard)]
    [InlineData(VoiceOutcome.NoMicrophone)]
    [InlineData(VoiceOutcome.Unavailable)]
    public void WithoutAnApp_ExplainsInThePanel(VoiceOutcome outcome)
    {
        Answer(outcome, "Teste.");

        Assert.Equal(WindowMode.Search, _chico.Mode);
        Assert.NotEmpty(_chico.Search.Message);
        Assert.Empty(ShownNames());
        Assert.False(_chico.Search.ShowsAddButton);
        Assert.DoesNotContain("Enter", _chico.Search.Footer);
    }

    [Fact]
    public void AnAppThatDoesNotOpen_IsExplained()
    {
        _apps.OpenFails = true;
        Toggle();
        _listener.StopListening();
        _listener.Finish(VoiceOutcome.Certain, "Abre o Spotify.", Spotify);
        WaitFor(() => _apps.Opened.Count > 0);
        _time.Advance(VoiceViewModel.ShortestThinking);
        WaitFor(() => _chico.Mode is WindowMode.Search);

        Assert.Contains("Spotify", _chico.Search.Message);
    }

    [Fact]
    public void TheAnswer_IsGoneAfterTypingOrClosing()
    {
        _apps.Saved = [];
        Answer(VoiceOutcome.Unsure, "Abre o Visual Studio.", Code, Insiders);

        _chico.Search.Query = "x";
        Assert.Empty(ShownNames());
        Assert.False(_chico.Search.IsAnswering);

        _chico.CollapseCommand.Execute(null);
        _chico.ToggleSearchCommand.Execute(null);
        Assert.DoesNotContain("Ouvi", _chico.Search.Message);
    }

    [Fact]
    public void InTheChat_ListensWithoutClosingIt()
    {
        _chico.OpenChatCommand.Execute(null);

        Toggle();
        Assert.Equal(WindowMode.Chat, _chico.Mode);
        Assert.Equal(AgentState.Listening, _chico.State);

        Toggle();
        WaitFor(() => !_chico.Voice.IsBusy);
        Assert.Equal(WindowMode.Chat, _chico.Mode);
    }

    [Fact]
    public void AReminder_WaitsForThePersonToFinishSpeaking()
    {
        Toggle();

        _reminders.Ring("Café");
        Assert.Equal(AgentState.Listening, _chico.State);
        Assert.Equal(WindowMode.Pill, _chico.Mode);

        Toggle();
        WaitFor(() => !_chico.Voice.IsBusy);
        Assert.Equal(WindowMode.Alert, _chico.Mode);
        Assert.Equal(AgentState.Alert, _chico.State);
        _chico.CollapseCommand.Execute(null);
    }

    private void Toggle()
    {
        // Aqui, e não no construtor, porque o xUnit troca o contexto antes de cada teste. Depois, ele mesmo o desfaz.
        SynchronizationContext.SetSynchronizationContext(_screen);
        _chico.ToggleVoiceCommand.Execute(null);
    }

    private void Answer(VoiceOutcome outcome, string heard, params AppEntry[] apps)
    {
        Toggle();
        _listener.StopListening();
        _listener.Finish(outcome, heard, apps);
        WaitFor(() => _chico.Mode is WindowMode.Search);
    }

    private IEnumerable<string> ShownNames() => _chico.Search.Rows.SelectMany(row => row).Select(tile => tile.Name);

    private void WaitFor(Func<bool> condition) => _screen.RunUntil(condition);

    private sealed class MemoryStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
