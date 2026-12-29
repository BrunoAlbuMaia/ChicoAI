namespace ChicoAI.App.Models;

/// <summary>Algo que o Chico deve lembrar, e quando.</summary>
public sealed record Reminder(Guid Id, string Text, DateTimeOffset DueAt, ReminderStatus Status);
