using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class ChicoSectionViewModelTests
{
    [Fact]
    public void ChangingBlink_UpdatesManagerAndNotifiesSection()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var section = new ChicoSectionViewModel(settingsManager);
        string? property = null;
        section.PropertyChanged += (_, e) => property = e.PropertyName;

        section.Blink = false;

        Assert.False(settingsManager.Current.Blink);
        Assert.Equal(string.Empty, property);
    }

    [Fact]
    public void Dispose_StopsListeningToChanges()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var section = new ChicoSectionViewModel(settingsManager);
        section.Dispose();
        bool notified = false;
        section.PropertyChanged += (_, _) => notified = true;

        settingsManager.Change(settingsManager.Current with { Blink = false });

        Assert.False(notified);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
