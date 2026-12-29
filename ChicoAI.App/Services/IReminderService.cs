using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes e avisa quando chega a hora de cada um.</summary>
public interface IReminderService
{
    /// <summary>Ocorre uma vez por lembrete, na hora marcada. Se vários vencem juntos, o mais antigo vem primeiro.</summary>
    event EventHandler<Reminder>? Due;

    /// <summary>Ocorre quando um lembrete entra, sai, muda de hora ou começa a tocar.</summary>
    event EventHandler? Changed;

    /// <summary>Os lembretes que ainda não foram concluídos, sem ordem definida.</summary>
    IReadOnlyList<Reminder> Reminders { get; }

    /// <summary>Verdadeiro se a última mudança não pôde ser gravada e se perde ao fechar o Chico.</summary>
    bool SaveFailed { get; }

    /// <summary>Marca um lembrete. Com a hora no passado, ele avisa em seguida.</summary>
    void Add(string text, DateTimeOffset dueAt);

    /// <summary>Marca de novo para daqui a esse tempo. Não faz nada se o lembrete não existir.</summary>
    void Snooze(Guid id, TimeSpan delay);

    /// <summary>Conclui ou apaga o lembrete, que não avisa mais. Não faz nada se ele não existir.</summary>
    void Complete(Guid id);
}
