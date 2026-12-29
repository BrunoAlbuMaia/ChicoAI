using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Um arquivo de lembretes que só existe na memória.</summary>
internal sealed class FakeReminderStorage : IReminderStorage
{
    public IReadOnlyList<Reminder> Saved { get; set; } = [];

    public int SaveCount { get; private set; }

    public bool Fails { get; set; }

    public IReadOnlyList<Reminder> Load() => Saved;

    public bool Save(IReadOnlyCollection<Reminder> reminders)
    {
        SaveCount++;

        if (!Fails)
        {
            Saved = [.. reminders];
        }

        return !Fails;
    }
}
