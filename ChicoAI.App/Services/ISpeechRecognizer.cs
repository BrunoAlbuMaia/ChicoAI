namespace ChicoAI.App.Services;

/// <summary>Transforma a fala em texto.</summary>
public interface ISpeechRecognizer
{
    /// <summary>Ouve até a pessoa terminar uma frase, ou até o som acabar.</summary>
    /// <param name="sound">Os pedaços de som, no formato do <see cref="IMicrophone"/>.</param>
    /// <returns>A frase, ou um texto vazio se ninguém falou.</returns>
    /// <exception cref="VoiceException">O reconhecimento de voz não funciona neste computador.</exception>
    Task<string> RecognizeAsync(IAsyncEnumerable<float[]> sound, CancellationToken cancellation);
}
