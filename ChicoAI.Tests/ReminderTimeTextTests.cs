using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

public sealed class ReminderTimeTextTests
{
    // O relógio do teste está em 29/12/2026, às 15:00, no fuso -03:00.
    [Theory]
    [InlineData("2026-12-29T18:30:00Z", "Hoje, 15:30")]
    [InlineData("2026-12-30T02:59:00Z", "Hoje, 23:59")]
    [InlineData("2026-12-30T12:00:00Z", "Amanhã, 9:00")]
    [InlineData("2026-12-28T18:00:00Z", "Ontem, 15:00")]
    [InlineData("2026-12-20T18:00:00Z", "20/12, 15:00")]
    [InlineData("2027-01-05T18:00:00Z", "05/01/2027, 15:00")]
    public void For_WritesAsAPersonWould(string dueAt, string expected) =>
        Assert.Equal(expected, ReminderTimeText.For(DateTimeOffset.Parse(dueAt), new ManualTimeProvider()));
}
