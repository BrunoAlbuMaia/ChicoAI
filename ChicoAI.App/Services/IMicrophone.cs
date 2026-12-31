namespace ChicoAI.App.Services;

/// <summary>Grava o som do microfone.</summary>
public interface IMicrophone
{
    /// <summary>Abre o microfone e entrega o som em pedaços, até o cancelamento. Só termina depois de fechá-lo.</summary>
    /// <param name="onSound">Recebe cada pedaço, em outra thread: 16 mil amostras por segundo, de -1 a 1.</param>
    /// <param name="stop">Fecha o microfone. É o jeito normal de terminar, e não causa exceção.</param>
    /// <exception cref="VoiceException">Não há microfone, ou o Windows não deixa usá-lo.</exception>
    Task RecordAsync(Action<float[]> onSound, CancellationToken stop);
}
