using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Guarda o que foi pedido, e quem decide quando chega a hora é o teste.</summary>
internal sealed class FakeReminderService : IReminderService
{
    public event EventHandler<Reminder>? Due;

    public event EventHandler? Changed;

    public List<Reminder> Items { get; } = [];

    public IReadOnlyList<Reminder> Reminders => Items;

    public bool SaveFailed { get; set; }

    public List<(string Text, DateTimeOffset DueAt)> Added { get; } = [];

    public List<(Guid Id, TimeSpan Delay)> Snoozed { get; } = [];

    public List<Guid> Completed { get; } = [];

    public void Add(string text, DateTimeOffset dueAt) => Added.Add((text, dueAt));

    public void Snooze(Guid id, TimeSpan delay) => Snoozed.Add((id, delay));

    public void Complete(Guid id) => Completed.Add(id);

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    public Reminder Ring(string text, DateTimeOffset dueAt = default)
    {
        var reminder = new Reminder(Guid.NewGuid(), text, dueAt, ReminderStatus.Ringing);
        Due?.Invoke(this, reminder);
        return reminder;
    }
}
