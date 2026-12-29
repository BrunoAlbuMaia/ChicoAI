using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes e avisa quando chega a hora de cada um.</summary>
public interface IReminderService
{
    /// <summary>Ocorre uma vez por lembrete, na hora marcada. Se vários vencem juntos, o mais antigo vem primeiro.</summary>
    event EventHandler<Reminder>? Due;

    /// <summary>Marca um lembrete. Com a hora no passado, ele avisa em seguida.</summary>
    void Add(string text, DateTimeOffset dueAt);

    /// <summary>Marca de novo para daqui a esse tempo. Não faz nada se o lembrete não existir.</summary>
    void Snooze(Guid id, TimeSpan delay);

    /// <summary>Conclui o lembrete, que não avisa mais. Não faz nada se ele não existir.</summary>
    void Complete(Guid id);
}
