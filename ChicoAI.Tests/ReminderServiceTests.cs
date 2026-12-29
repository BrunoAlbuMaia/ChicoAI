using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class ReminderServiceTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly List<Reminder> _rang = [];
    private readonly ReminderService _service;

    public ReminderServiceTests()
    {
        // Sem contexto, o aviso chega na mesma hora em que o relógio anda.
        SynchronizationContext? previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        _service = new ReminderService(_time);
        SynchronizationContext.SetSynchronizationContext(previousContext);

        _service.Due += (_, reminder) => _rang.Add(reminder);
    }

    [Fact]
    public void Rings_OnlyAtTheTime_AndOnlyOnce()
    {
        AddIn("Café", minutes: 10);

        _time.Advance(TimeSpan.FromMinutes(9));
        Assert.Empty(_rang);

        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal("Café", Assert.Single(_rang).Text);
        Assert.Equal(ReminderStatus.Ringing, _rang[0].Status);

        _time.Advance(TimeSpan.FromDays(3));
        Assert.Single(_rang);
    }

    [Fact]
    public void AddingSoonerOne_RingsItFirst()
    {
        AddIn("Depois", minutes: 30);
        AddIn("Antes", minutes: 5);

        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal("Antes", Assert.Single(_rang).Text);

        _time.Advance(TimeSpan.FromMinutes(25));
        Assert.Equal(["Antes", "Depois"], _rang.Select(reminder => reminder.Text));
    }

    [Fact]
    public void SeveralDueTogether_RingFromOldest()
    {
        AddIn("B", minutes: 2);
        AddIn("C", minutes: 2);
        AddIn("A", minutes: 1);

        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(["A", "B", "C"], _rang.Select(reminder => reminder.Text));
    }

    [Fact]
    public void Snooze_RingsAgainLater()
    {
        AddIn("Café", minutes: 1);
        _time.Advance(TimeSpan.FromMinutes(1));

        _service.Snooze(_rang[0].Id, TimeSpan.FromMinutes(10));

        _time.Advance(TimeSpan.FromMinutes(9));
        Assert.Single(_rang);
        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(2, _rang.Count);
        Assert.Equal(_rang[0].Id, _rang[1].Id);
    }

    [Fact]
    public void Complete_NeverRingsAgain()
    {
        AddIn("Café", minutes: 1);
        _time.Advance(TimeSpan.FromMinutes(1));

        _service.Complete(_rang[0].Id);
        _service.Snooze(_rang[0].Id, TimeSpan.FromMinutes(1));

        _time.Advance(TimeSpan.FromDays(1));
        Assert.Single(_rang);
    }

    [Fact]
    public void FarAwayReminder_StillRingsOnTime()
    {
        AddIn("Ano que vem", minutes: 100 * 24 * 60);

        for (int day = 0; day < 99; day++)
        {
            _time.Advance(TimeSpan.FromDays(1));
        }

        Assert.Empty(_rang);
        _time.Advance(TimeSpan.FromDays(1));
        Assert.Single(_rang);
    }

    [Fact]
    public void AddingWhileRinging_Works()
    {
        _service.Due += (_, reminder) =>
        {
            if (reminder.Text == "Primeiro")
            {
                AddIn("Segundo", minutes: 1);
            }
        };
        AddIn("Primeiro", minutes: 1);

        _time.Advance(TimeSpan.FromMinutes(1));
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(["Primeiro", "Segundo"], _rang.Select(reminder => reminder.Text));
    }

    [Fact]
    public void Dispose_StopsRinging()
    {
        AddIn("Café", minutes: 1);

        _service.Dispose();
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.Empty(_rang);
    }

    private void AddIn(string text, int minutes) => _service.Add(text, _time.GetUtcNow() + TimeSpan.FromMinutes(minutes));
}
