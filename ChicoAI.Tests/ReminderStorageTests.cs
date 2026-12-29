using System.IO;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class ReminderStorageTests : IDisposable
{
    private static readonly Reminder Coffee = new(
        Guid.NewGuid(), "Café às 3, \"já\"", new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.FromHours(-3)), ReminderStatus.Waiting);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ChicoAI.Tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "lembretes.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsNothing() => Assert.Empty(new ReminderStorage(FilePath).Load());

    [Fact]
    public void SaveAndLoad_KeepsReminders_WaitingAgain()
    {
        Assert.True(new ReminderStorage(FilePath).Save([Coffee with { Status = ReminderStatus.Ringing }]));

        Assert.Equal([Coffee], new ReminderStorage(FilePath).Load());
    }

    [Fact]
    public void Load_UnreadableFile_KeepsACopy_AndCanSaveAgain()
    {
        Write("isto não é json");
        var storage = new ReminderStorage(FilePath);

        Assert.Empty(storage.Load());
        Assert.True(storage.Save([Coffee]));

        Assert.Equal("isto não é json", File.ReadAllText(FilePath + ".ilegivel"));
        Assert.Equal([Coffee], new ReminderStorage(FilePath).Load());
    }

    [Fact]
    public void Load_FileInUse_NeverOverwritesIt()
    {
        new ReminderStorage(FilePath).Save([Coffee]);
        var storage = new ReminderStorage(FilePath);

        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Empty(storage.Load());
        }

        Assert.False(storage.Save([]));
        Assert.Equal([Coffee], new ReminderStorage(FilePath).Load());
    }

    [Fact]
    public void Load_SkipsBrokenEntries()
    {
        Write("""[null, {"Texto": " "}, {"Id": "6a4fd3a8-6b8e-4a52-9d3c-0d5b7f3c1e11", "Texto": "Café", "Hora": "2026-12-30T09:00:00-03:00"}]""");

        Assert.Equal("Café", Assert.Single(new ReminderStorage(FilePath).Load()).Text);
    }

    private void Write(string text)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, text);
    }
}
