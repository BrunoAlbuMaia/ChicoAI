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

        chico.ToggleExpansionCommand.Execute(null);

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
    public void ToggleMicrophone_ChangesState()
    {
        var (chico, _, _) = Create();

        Assert.True(chico.IsMicrophoneMuted);
        chico.ToggleMicrophoneCommand.Execute(null);
        Assert.False(chico.IsMicrophoneMuted);
    }

    private static (ChicoViewModel Chico, FakeInactivityTimer Timer, SettingsManager SettingsManager) Create()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var inactivityTimer = new FakeInactivityTimer();
        var config = new ConfigViewModel(
            [new ChicoSectionViewModel(settingsManager), new AudioSectionViewModel()],
            settingsManager);
        var chico = new ChicoViewModel(inactivityTimer, settingsManager, config);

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
