namespace ChicoAI.App.Models;

/// <summary>Em que ponto está um lembrete. Concluído, ele deixa de existir.</summary>
public enum ReminderStatus
{
    /// <summary>A hora ainda não chegou.</summary>
    Waiting,

    /// <summary>A hora chegou, e a pessoa ainda não respondeu.</summary>
    Ringing
}
