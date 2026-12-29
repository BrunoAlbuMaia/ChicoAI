using ChicoAI.App.Models;
using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

// O relógio do teste começa em 29/12/2026, às 15:00.
public sealed class ReminderViewModelTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly FakeReminderService _service = new();
    private readonly ReminderViewModel _reminder;

    public ReminderViewModelTests()
    {
        _reminder = new ReminderViewModel(_service, _time);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Café", true)]
    public void Create_NeedsText(string text, bool expected)
    {
        _reminder.Text = text;

        Assert.Equal(expected, _reminder.CreateCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(ReminderTimeOption.TenMinutes, "2026-12-29T15:10:00-03:00")]
    [InlineData(ReminderTimeOption.OneHour, "2026-12-29T16:00:00-03:00")]
    [InlineData(ReminderTimeOption.Tomorrow, "2026-12-30T09:00:00-03:00")]
    public void Create_UsesTheChosenTime(ReminderTimeOption when, string expected)
    {
        _reminder.Text = " Café ";
        _reminder.When = when;

        _reminder.CreateCommand.Execute(null);

        Assert.Equal(("Café", DateTimeOffset.Parse(expected)), Assert.Single(_service.Added));
    }

    [Fact]
    public void TenMinutes_CountFromTheClick()
    {
        _reminder.Text = "Café";
        _time.Advance(TimeSpan.FromMinutes(5));

        _reminder.CreateCommand.Execute(null);

        Assert.Equal(_time.GetUtcNow() + TimeSpan.FromMinutes(10), _service.Added[0].DueAt);
    }

    [Fact]
    public void Custom_SuggestsOneHourFromNow()
    {
        _reminder.When = ReminderTimeOption.Custom;

        Assert.Equal("29/12/2026", _reminder.CustomDate);
        Assert.Equal("16:00", _reminder.CustomTime);
        Assert.True(_reminder.IsCustomTime);
        Assert.Empty(_reminder.TimeNote);
    }

    [Theory]
    [InlineData("29/12/2026", "15:01", true)]
    [InlineData("1/1/2027", "8:05", true)]
    [InlineData("29/12/2026", "15:00", false)]
    [InlineData("28/12/2026", "23:00", false)]
    [InlineData("31/02/2027", "10:00", false)]
    [InlineData("12/30/2026", "10:00", false)]
    [InlineData("30/12/2026", "25:00", false)]
    [InlineData("30/12/2026", "", false)]
    [InlineData("31/12/9999", "23:59", false)]
    [InlineData("1/1/0001", "0:00", false)]
    public void Custom_NeedsAValidFutureTime(string date, string hour, bool expected)
    {
        _reminder.Text = "Café";
        _reminder.When = ReminderTimeOption.Custom;
        _reminder.CustomDate = date;
        _reminder.CustomTime = hour;

        Assert.Equal(expected, _reminder.CreateCommand.CanExecute(null));
        Assert.Equal(expected, _reminder.TimeNote.Length == 0);
    }

    [Fact]
    public void Create_WhenTheTimePassedMeanwhile_ExplainsAndKeepsTheText()
    {
        _reminder.Text = "Café";
        _reminder.When = ReminderTimeOption.Custom;
        _time.Advance(TimeSpan.FromHours(2));

        _reminder.CreateCommand.Execute(null);

        Assert.Empty(_service.Added);
        Assert.Equal("Café", _reminder.Text);
        Assert.Equal("Esse horário já passou.", _reminder.TimeNote);
    }

    [Fact]
    public void Scheduled_ShowsOnlyTheWaitingOnes_FromTheNearest()
    {
        DateTimeOffset now = _time.GetUtcNow();
        _service.Items.Add(new Reminder(Guid.NewGuid(), "Longe", now + TimeSpan.FromDays(1), ReminderStatus.Waiting));
        _service.Items.Add(new Reminder(Guid.NewGuid(), "Perto", now + TimeSpan.FromHours(1), ReminderStatus.Waiting));
        _service.Items.Add(new Reminder(Guid.NewGuid(), "Tocando", now, ReminderStatus.Ringing));
        Assert.False(_reminder.HasScheduled);

        _service.RaiseChanged();

        Assert.True(_reminder.HasScheduled);
        Assert.Equal(["Perto", "Longe"], _reminder.Scheduled.Select(item => item.Text));
        Assert.Equal(["Hoje, 16:00", "Amanhã, 15:00"], _reminder.Scheduled.Select(item => item.Time));

        _reminder.DeleteCommand.Execute(_reminder.Scheduled[0]);
        Assert.Equal([_service.Items[1].Id], _service.Completed);
    }

    [Fact]
    public void Create_WhenSavingFails_WarnsAndStaysOpen()
    {
        bool created = false;
        _reminder.Created += (_, _) => created = true;
        _reminder.Text = "Café";
        _service.SaveFailed = true;

        _reminder.CreateCommand.Execute(null);
        _service.RaiseChanged();

        Assert.False(created);
        Assert.Single(_service.Added);
        Assert.Empty(_reminder.Text);
        Assert.NotEmpty(_reminder.SaveNote);
    }

    [Fact]
    public void Create_ClearsEverythingForTheNextOne()
    {
        bool created = false;
        _reminder.Created += (_, _) => created = true;
        _reminder.Text = "Café";
        _reminder.When = ReminderTimeOption.Custom;

        _reminder.CreateCommand.Execute(null);

        Assert.True(created);
        Assert.Empty(_reminder.Text);
        Assert.Empty(_reminder.CustomDate);
        Assert.Equal(ReminderTimeOption.TenMinutes, _reminder.When);
        Assert.False(_reminder.CreateCommand.CanExecute(null));
    }
}
