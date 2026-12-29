using System.Text.Json.Serialization;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes em um arquivo JSON.</summary>
public sealed class ReminderStorage(string filePath) : IReminderStorage
{
    private readonly JsonListFile<SavedReminder> _file = new(filePath);

    // O arquivo pode ter sido editado à mão.
    public IReadOnlyList<Reminder> Load() =>
    [
        .. _file.Load()
            .Where(reminder => !string.IsNullOrWhiteSpace(reminder.Text))
            .DistinctBy(reminder => reminder.Id)
            .Select(reminder => new Reminder(reminder.Id, reminder.Text!, reminder.DueAt, ReminderStatus.Waiting))
    ];

    public bool Save(IReadOnlyCollection<Reminder> reminders) =>
        _file.Save(reminders.Select(reminder => new SavedReminder(reminder.Id, reminder.Text, reminder.DueAt)));

    /// <summary>O lembrete como fica no arquivo. Sem a situação: ao abrir, todos esperam a hora, e os vencidos avisam.</summary>
    private sealed record SavedReminder(
        [property: JsonPropertyName("Id")] Guid Id,
        [property: JsonPropertyName("Texto")] string? Text,
        [property: JsonPropertyName("Hora")] DateTimeOffset DueAt);
}
