using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

/// <summary>Como o Chico reage aos lembretes: quando se abre, quando espera e como ficam os olhos.</summary>
public sealed class ChicoReminderTests
{
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(30);

    private readonly ManualTimeProvider _time = new();
    private readonly FakeReminderService _service = new();
    private readonly FakeReminderSound _sound = new();
    private readonly SettingsManager _settings = new(new MemoryStorage());
    private readonly InactivityTimer _inactivityTimer = new();
    private readonly ChicoViewModel _chico;

    public ChicoReminderTests()
    {
        _chico = new ChicoViewModel(
            _inactivityTimer,
            _settings,
            new ConfigViewModel([new ShortcutsSectionViewModel()], _settings),
            new ChatViewModel(new ControlledChatService()),
            new TranslatorViewModel(new ControlledTranslatorService(), new FakeClipboard(), _time),
            new ReminderViewModel(_service, _time),
            new AlertViewModel(_service, _sound, _settings, _time),
            new FakeApps().CreateSearch(),
            new VoiceViewModel(new ControlledVoiceListener(), new FakeApps(), _time),
            new SelectionViewModel(new FakeSelectedText(), new ControlledTranslatorService()),
            _time);
    }

    [Fact]
    public void Due_OpensAlert_EvenWhenHidden()
    {
        _chico.ToggleVisibilityCommand.Execute(null);

        Ring("Café");

        Assert.True(_chico.IsVisible);
        Assert.Equal(WindowMode.Alert, _chico.Mode);
        Assert.Equal(AgentState.Alert, _chico.State);
        Assert.Equal("Café", _chico.Alerts.Current?.Text);
        Assert.Equal("Lembrete · agora", _chico.Alerts.Title);
    }

    [Fact]
    public void Sound_PlaysOncePerReminder_UnlessTurnedOff()
    {
        _chico.OpenChatCommand.Execute(null);
        Ring("Um");
        Assert.Equal(1, _sound.PlayCount);

        _chico.CollapseCommand.Execute(null);
        Assert.Equal(1, _sound.PlayCount);

        _settings.Change(_settings.Current with { ReminderSound = false });
        Ring("Dois");
        Assert.Equal(1, _sound.PlayCount);
    }

    [Fact]
    public void Complete_ClosesAlert_AndEyesRest()
    {
        Reminder reminder = Ring("Café");

        _chico.Alerts.CompleteCommand.Execute(null);

        Assert.Equal([reminder.Id], _service.Completed);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal(AgentState.Idle, _chico.State);
    }

    [Fact]
    public void Snooze_AsksForTenMinutes_AndCloses()
    {
        Reminder reminder = Ring("Café");

        _chico.Alerts.SnoozeCommand.Execute(null);

        Assert.Equal([(reminder.Id, TimeSpan.FromMinutes(10))], _service.Snoozed);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal(AgentState.Idle, _chico.State);
    }

    [Fact]
    public void NoAnswer_Shrinks_KeepsRedEyes_AndClickReopens()
    {
        Ring("Café");

        _time.Advance(AnswerTime - TimeSpan.FromSeconds(1));
        Assert.Equal(WindowMode.Alert, _chico.Mode);
        _time.Advance(TimeSpan.FromSeconds(1));
        WaitFor(() => _chico.Mode is WindowMode.Pill);

        Assert.Equal(AgentState.Alert, _chico.State);

        _time.Advance(TimeSpan.FromMinutes(5));
        _chico.ExpandCommand.Execute(null);

        Assert.Equal(WindowMode.Alert, _chico.Mode);
        Assert.Equal("Lembrete atrasado · Hoje, 15:00", _chico.Alerts.Title);
    }

    [Fact]
    public void Reopening_RestartsTheThirtySeconds()
    {
        Ring("Café");
        _time.Advance(TimeSpan.FromSeconds(20));
        _chico.CollapseCommand.Execute(null);
        _chico.ExpandCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(20));

        Assert.Equal(WindowMode.Alert, _chico.Mode);
    }

    [Fact]
    public void Several_ShowOneAtATime()
    {
        Ring("Um");
        Ring("Dois");
        Assert.Equal("Um", _chico.Alerts.Current?.Text);

        _chico.Alerts.CompleteCommand.Execute(null);

        Assert.Equal(WindowMode.Alert, _chico.Mode);
        Assert.Equal("Dois", _chico.Alerts.Current?.Text);

        _chico.Alerts.CompleteCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
    }

    [Fact]
    public void WithAPanelOpen_WaitsForItToClose()
    {
        _chico.OpenTranslatorCommand.Execute(null);

        Ring("Café");

        Assert.Equal(WindowMode.Translator, _chico.Mode);
        Assert.Equal(AgentState.Alert, _chico.State);

        _chico.ToggleTranslatorCommand.Execute(null);
        Assert.Equal(WindowMode.Alert, _chico.Mode);

        // Já visto, ele não insiste a cada painel que fecha.
        _chico.CollapseCommand.Execute(null);
        _chico.OpenChatCommand.Execute(null);
        _chico.CollapseCommand.Execute(null);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal(AgentState.Alert, _chico.State);
    }

    [Fact]
    public void Hiding_ShowsAnUnseenAlertFirst()
    {
        _chico.OpenChatCommand.Execute(null);
        Ring("Café");

        _chico.ToggleVisibilityCommand.Execute(null);

        Assert.True(_chico.IsVisible);
        Assert.Equal(WindowMode.Alert, _chico.Mode);

        _chico.ToggleVisibilityCommand.Execute(null);
        Assert.False(_chico.IsVisible);
    }

    [Fact]
    public void ToggleReminder_OpensAndCloses_KeepingTheText()
    {
        _chico.ToggleVisibilityCommand.Execute(null);

        _chico.ToggleReminderCommand.Execute(null);
        _chico.NewReminder.Text = "Café";

        Assert.True(_chico.IsVisible);
        Assert.Equal(WindowMode.Reminder, _chico.Mode);

        _chico.ToggleReminderCommand.Execute(null);

        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal("Café", _chico.NewReminder.Text);
    }

    [Fact]
    public void Creating_SmilesAndGoesBackToThePill()
    {
        _chico.ToggleReminderCommand.Execute(null);
        _chico.NewReminder.Text = "Café";

        _chico.NewReminder.CreateCommand.Execute(null);

        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal(AgentState.Happy, _chico.State);

        _time.Advance(TimeSpan.FromSeconds(2));
        WaitFor(() => _chico.State is AgentState.Idle);
    }

    [Fact]
    public void Alert_StaysOnTop_EvenIfThePersonTurnedItOff()
    {
        _settings.Change(_settings.Current with { AlwaysOnTop = false });
        Assert.False(_chico.StaysOnTop);

        Ring("Café");
        Assert.True(_chico.StaysOnTop);

        _chico.Alerts.CompleteCommand.Execute(null);
        Assert.False(_chico.StaysOnTop);
    }

    [Fact]
    public void Dispose_StopsListening()
    {
        _chico.Dispose();

        Ring("Café");

        Assert.Equal(WindowMode.Pill, _chico.Mode);
        Assert.Equal(AgentState.Idle, _chico.State);
    }

    private static void WaitFor(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(5)));

    private Reminder Ring(string text)
    {
        // Com o contexto do xUnit, o teste só terminaria depois dos 30 segundos do alerta, que aqui não passam sozinhos.
        SynchronizationContext.SetSynchronizationContext(null);
        return _service.Ring(text, _time.GetUtcNow());
    }

    private sealed class MemoryStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
