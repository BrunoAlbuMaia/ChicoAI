using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class SettingsManagerTests
{
    [Fact]
    public void Change_WithSameValues_DoesNotSaveOrNotify()
    {
        var storage = new FakeStorage();
        var settingsManager = new SettingsManager(storage);
        int notifications = 0;
        settingsManager.Changed += (_, _) => notifications++;

        settingsManager.Change(new AppSettings());

        Assert.Equal(0, storage.SaveCount);
        Assert.Equal(0, notifications);
    }

    [Fact]
    public void Change_SavesAndNotifies()
    {
        var storage = new FakeStorage();
        var settingsManager = new SettingsManager(storage);
        var updated = new AppSettings { Blink = false };
        int notifications = 0;
        settingsManager.Changed += (_, _) => notifications++;

        settingsManager.Change(updated);

        Assert.Equal(updated, settingsManager.Current);
        Assert.Equal(updated, storage.LastSaved);
        Assert.Equal(1, storage.SaveCount);
        Assert.Equal(1, notifications);
        Assert.False(settingsManager.SaveFailed);
    }

    [Fact]
    public void Change_WhenSaveFails_KeepsChoiceAndNotifies()
    {
        var storage = new FakeStorage { SaveResult = false };
        var settingsManager = new SettingsManager(storage);
        var updated = new AppSettings { Blink = false };
        int notifications = 0;
        settingsManager.Changed += (_, _) => notifications++;

        settingsManager.Change(updated);

        Assert.Equal(updated, settingsManager.Current);
        Assert.True(settingsManager.SaveFailed);
        Assert.Equal(1, notifications);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public bool SaveResult { get; set; } = true;

        public int SaveCount { get; private set; }

        public AppSettings? LastSaved { get; private set; }

        public AppSettings Load() => new();

        public bool Save(AppSettings settings)
        {
            SaveCount++;
            LastSaved = settings;
            return SaveResult;
        }
    }
}
