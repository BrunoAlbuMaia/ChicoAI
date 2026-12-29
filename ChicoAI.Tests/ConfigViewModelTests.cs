using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class ConfigViewModelTests
{
    [Fact]
    public void NoSections_Throws()
    {
        var settingsManager = new SettingsManager(new FakeStorage());

        Assert.Throws<InvalidOperationException>(() => new ConfigViewModel([], settingsManager));
    }

    [Fact]
    public void SaveFailed_FollowsManager()
    {
        var storage = new FakeStorage { SaveResult = false };
        var settingsManager = new SettingsManager(storage);
        var config = new ConfigViewModel([new AudioSectionViewModel(settingsManager)], settingsManager);

        settingsManager.Change(settingsManager.Current with { Blink = false });
        Assert.True(config.SaveFailed);

        storage.SaveResult = true;
        settingsManager.Change(settingsManager.Current with { Blink = true });
        Assert.False(config.SaveFailed);
    }

    [Fact]
    public void SelectFirst_SelectsFirst()
    {
        var settingsManager = new SettingsManager(new FakeStorage());
        var config = new ConfigViewModel(
            [new AudioSectionViewModel(settingsManager), new ChicoSectionViewModel(settingsManager)],
            settingsManager);
        config.SelectedSection = config.Sections[1];

        config.SelectFirst();

        Assert.Same(config.Sections[0], config.SelectedSection);
    }

    [Fact]
    public void Dispose_StopsListeningToManager()
    {
        var storage = new FakeStorage { SaveResult = false };
        var settingsManager = new SettingsManager(storage);
        var config = new ConfigViewModel([new AudioSectionViewModel(settingsManager)], settingsManager);
        config.Dispose();

        settingsManager.Change(settingsManager.Current with { Blink = false });

        Assert.False(config.SaveFailed);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public bool SaveResult { get; set; } = true;

        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => SaveResult;
    }
}
