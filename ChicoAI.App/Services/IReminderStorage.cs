using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes entre uma abertura e outra do Chico.</summary>
public interface IReminderStorage
{
    /// <summary>Lê os lembretes, todos esperando a hora. Devolve uma lista vazia se não houver ou se não for possível ler.</summary>
    IReadOnlyList<Reminder> Load();

    /// <summary>Grava a lista no lugar da anterior.</summary>
    /// <returns>Falso se não foi possível gravar.</returns>
    bool Save(IReadOnlyCollection<Reminder> reminders);
}
