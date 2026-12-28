using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class GeneralSectionViewModelTests
{
    [Fact]
    public void Version_IsNotEmpty()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var section = new GeneralSectionViewModel(settingsManager, new FakeStartup());

        Assert.False(string.IsNullOrWhiteSpace(section.Version));
    }

    [Fact]
    public void StartWithWindows_ReadsAndWritesToWindows()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var startup = new FakeStartup();
        var section = new GeneralSectionViewModel(settingsManager, startup);

        section.StartWithWindows = true;
        Assert.True(startup.IsEnabled);
        Assert.True(section.StartWithWindows);

        section.StartWithWindows = false;
        Assert.False(startup.IsEnabled);
        Assert.False(section.StartWithWindows);
    }

    [Fact]
    public void StartWithWindows_WhenWindowsRefuses_KeepsPreviousValue()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var startup = new FakeStartup { Aceita = false };
        var section = new GeneralSectionViewModel(settingsManager, startup);

        section.StartWithWindows = true;

        Assert.False(section.StartWithWindows);
    }

    [Fact]
    public void RestoreDefaults_ResetsSettingsAndDisablesStartup()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var startup = new FakeStartup { IsEnabled = true };
        var section = new GeneralSectionViewModel(settingsManager, startup);
        settingsManager.Change(new AppSettings { AlwaysOnTop = false, SleepAfterMinutes = 5 });

        section.RestoreDefaultsCommand.Execute(null);

        Assert.Equal(new AppSettings(), settingsManager.Current);
        Assert.False(startup.IsEnabled);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }

    private sealed class FakeStartup : IWindowsStartup
    {
        public bool IsEnabled { get; set; }

        public bool Aceita { get; set; } = true;

        public bool SetEnabled(bool enabled)
        {
            if (!Aceita)
            {
                return false;
            }

            IsEnabled = enabled;
            return true;
        }
    }
}
