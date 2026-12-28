namespace ChicoAI.App.Services;

/// <summary>Mede o tempo sem interação e avisa quando ele termina.</summary>
public interface IInactivityTimer
{
    /// <summary>
    /// Ocorre uma vez, quando o tempo sem interação termina, na mesma thread em que o contador foi criado
    /// quando há um SynchronizationContext; sem ele, na thread do timer.
    /// </summary>
    event EventHandler? Elapsed;

    /// <summary>Começa a contar do zero, mesmo se já estiver contando.</summary>
    void Restart(TimeSpan timeout);

    /// <summary>Para de contar. Não faz nada se já estiver parado.</summary>
    void Stop();
}
