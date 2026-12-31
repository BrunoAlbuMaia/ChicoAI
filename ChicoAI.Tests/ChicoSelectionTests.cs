using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

/// <summary>Traduzir o texto selecionado em outro programa: a troca, o painel e os olhos.</summary>
public sealed class ChicoSelectionTests : IDisposable
{
    private readonly ScreenThread _screen = new();
    private readonly ManualTimeProvider _time = new();
    private readonly FakeSelectedText _program = new() { Text = "te aviso amanhã" };
    private readonly ControlledTranslatorService _service = new();
    private readonly ControlledTranslatorService _panelService = new();
    private readonly FakeReminderService _reminders = new();
    private readonly InactivityTimer _inactivityTimer = new();
    private readonly ChicoViewModel _chico;

    public ChicoSelectionTests()
    {
        var settings = new SettingsManager(new MemoryStorage());
        _chico = new ChicoViewModel(
            _inactivityTimer,
            settings,
            new ConfigViewModel([new ShortcutsSectionViewModel()], settings),
            new ChatViewModel(new ControlledChatService()),
            new TranslatorViewModel(_panelService, new FakeClipboard(), _time),
            new ReminderViewModel(_reminders, _time),
            new AlertViewModel(_reminders, new FakeReminderSound(), settings, _time),
            new FakeApps().CreateSearch(),
            new VoiceViewModel(new ControlledVoiceListener(), new FakeApps(), _time),
            new SelectionViewModel(_program, _service),
            _time);
    }

    public void Dispose()
    {
        _chico.Dispose();
        _inactivityTimer.Dispose();
    }

    [Fact]
    public void AltE_ReplacesTheText_WithoutOpeningAnything()
    {
        _program.Text = " te aviso amanhã\r\n";
        PressAltE();

        Assert.Equal(AgentState.Thinking, _chico.State);
        Assert.Equal(("te aviso amanhã", Language.Portuguese), (_service.Requests[0].Text, _service.Requests[0].Source));

        Reply("I'll let you know tomorrow");

        Assert.Equal(" I'll let you know tomorrow\r\n", _program.Text);
        Assert.Equal(AgentState.Happy, _chico.State);
        Assert.Equal(WindowMode.Pill, _chico.Mode);
    }

    [Fact]
    public void AltE_WhenThePersonMovedOn_ShowsTheTranslation_WithoutTakingTheKeyboard()
    {
        _program.HasMoved = true;
        bool? tookKeyboard = null;
        _chico.PropertyChanged += (_, e) => tookKeyboard = e.PropertyName is nameof(ChicoViewModel.Mode) ? _chico.TakesKeyboard : tookKeyboard;

        PressAltE();
        Reply("I'll let you know tomorrow");

        Assert.Equal("te aviso amanhã", _program.Text);
        Assert.Equal(WindowMode.Translator, _chico.Mode);
        Assert.Equal("I'll let you know tomorrow", _chico.Translator.Translation?.Text);
        Assert.False(tookKeyboard);
        Assert.True(_chico.TakesKeyboard);
    }

    [Fact]
    public void AltP_ShowsThePortuguese_WithoutTouchingTheText()
    {
        _program.Text = "See you tomorrow";
        PressAltP();
        Assert.Equal(Language.English, _service.Requests[0].Source);
        Reply("Até amanhã");

        Assert.Equal(0, _program.ReplaceCount);
        Assert.Equal(WindowMode.Translator, _chico.Mode);
        Assert.Equal(("See you tomorrow", "Inglês"), (_chico.Translator.Draft, _chico.Translator.SourceName));
        Assert.Equal("Até amanhã", _chico.Translator.Translation?.Text);

        // O painel recebe a tradução pronta: pedir de novo custaria duas vezes.
        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Empty(_panelService.Requests);
        Assert.Equal("Até amanhã", _chico.Translator.Translation?.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void WithNothingSelected_Explains(string? text)
    {
        _program.Text = text;
        PressAltE();

        Assert.Equal(WindowMode.Translator, _chico.Mode);
        Assert.Contains("texto selecionado", _chico.Translator.Error);
        Assert.False(_chico.Translator.IsWriting);
        Assert.Empty(_service.Requests);
    }

    [Fact]
    public void ATextOverTheLimit_IsNotSent()
    {
        _program.Text = new string('a', TranslatorViewModel.MaxTextLength + 1);
        PressAltE();

        Assert.Contains("5000", _chico.Translator.Error);
        Assert.Empty(_service.Requests);
    }

    [Fact]
    public void WhenTheApiIsOff_KeepsTheText_AndExplains()
    {
        PressAltE();
        _service.Requests[0].Reply.SetException(new ChicoApiException(isOffline: true));
        _screen.RunUntil(() => !_chico.Selection.IsBusy);

        Assert.Equal((0, "te aviso amanhã"), (_program.ReplaceCount, _program.Text));
        Assert.Equal("te aviso amanhã", _chico.Translator.Draft);
        Assert.Contains("não respondeu", _chico.Translator.Error);
    }

    [Theory]
    [InlineData("alt+e")]
    [InlineData("alt+p")]
    [InlineData("esc")]
    [InlineData("esconder")]
    public void GivingUp_ChangesNothing(string how)
    {
        PressAltE();

        (how switch
        {
            "alt+e" => _chico.TranslateSelectionToEnglishCommand,
            "alt+p" => _chico.TranslateSelectionToPortugueseCommand,
            "esc" => _chico.GoBackCommand,
            _ => _chico.ToggleVisibilityCommand
        }).Execute(null);
        _screen.RunUntil(() => !_chico.Selection.IsBusy);

        Assert.Equal((0, WindowMode.Pill), (_program.ReplaceCount, _chico.Mode));
        Assert.Equal(AgentState.Idle, _chico.State);
        Assert.Single(_service.Requests);
    }

    [Fact]
    public void AReminder_WaitsForTheText()
    {
        PressAltE();
        _reminders.Ring("Café");
        Assert.Equal((WindowMode.Pill, AgentState.Thinking), (_chico.Mode, _chico.State));

        Reply("I'll let you know tomorrow");

        Assert.Equal((WindowMode.Alert, AgentState.Alert), (_chico.Mode, _chico.State));
    }

    private void PressAltE() => Press(_chico.TranslateSelectionToEnglishCommand);

    private void PressAltP() => Press(_chico.TranslateSelectionToPortugueseCommand);

    private void Press(System.Windows.Input.ICommand command)
    {
        // Aqui, e não no construtor, porque o xUnit troca o contexto antes de cada teste.
        SynchronizationContext.SetSynchronizationContext(_screen);
        command.Execute(null);
    }

    private void Reply(string text)
    {
        Language source = _service.Requests[0].Source;
        Language target = source is Language.English ? Language.Portuguese : Language.English;
        _service.Requests[0].Reply.SetResult(new Translation(text, source, target));
        _screen.RunUntil(() => !_chico.Selection.IsBusy);
    }

    private sealed class MemoryStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
