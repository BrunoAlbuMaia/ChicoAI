using System.IO;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes em um arquivo JSON.</summary>
public sealed class ReminderStorage(string filePath) : IReminderStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    // Falso quando há um arquivo que não deu para ler nem copiar: gravar por cima perderia os lembretes dele.
    private bool _canReplaceFile = true;

    public IReadOnlyList<Reminder> Load()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return [];
            }

            SavedReminder?[] saved = JsonSerializer.Deserialize<SavedReminder?[]>(File.ReadAllText(filePath), Options) ?? [];

            // O arquivo pode ter sido editado à mão.
            return [.. saved
                .OfType<SavedReminder>()
                .Where(reminder => !string.IsNullOrWhiteSpace(reminder.Text))
                .DistinctBy(reminder => reminder.Id)
                .Select(reminder => new Reminder(reminder.Id, reminder.Text!, reminder.DueAt, ReminderStatus.Waiting))];
        }
        catch (JsonException)
        {
            _canReplaceFile = TryKeepCopy();
            return [];
        }
        catch (Exception error) when (IsFileError(error))
        {
            _canReplaceFile = false;
            return [];
        }
    }

    public bool Save(IReadOnlyCollection<Reminder> reminders)
    {
        if (!_canReplaceFile)
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            // Escreve ao lado e troca no fim, para uma queda de energia não deixar o arquivo pela metade.
            string temporaryFile = filePath + ".tmp";
            var saved = reminders.Select(reminder => new SavedReminder(reminder.Id, reminder.Text, reminder.DueAt));
            File.WriteAllText(temporaryFile, JsonSerializer.Serialize(saved, Options));
            File.Move(temporaryFile, filePath, overwrite: true);
            return true;
        }
        catch (Exception error) when (IsFileError(error))
        {
            return false;
        }
    }

    private static bool IsFileError(Exception error) =>
        error is IOException or UnauthorizedAccessException or SecurityException;

    private bool TryKeepCopy()
    {
        try
        {
            File.Copy(filePath, filePath + ".ilegivel", overwrite: true);
            return true;
        }
        catch (Exception error) when (IsFileError(error))
        {
            return false;
        }
    }

    /// <summary>O lembrete como fica no arquivo. Sem a situação: ao abrir, todos esperam a hora, e os vencidos avisam.</summary>
    private sealed record SavedReminder(
        [property: JsonPropertyName("Id")] Guid Id,
        [property: JsonPropertyName("Texto")] string? Text,
        [property: JsonPropertyName("Hora")] DateTimeOffset DueAt);
}
