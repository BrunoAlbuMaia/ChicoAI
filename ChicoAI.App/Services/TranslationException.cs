namespace ChicoAI.App.Services;

/// <summary>Não foi possível traduzir.</summary>
public sealed class TranslationException(bool isOffline, Exception? cause = null)
    : Exception("Não foi possível traduzir.", cause)
{
    /// <summary>Verdadeiro quando o tradutor nem atendeu, por estar desligado ou em outro endereço.</summary>
    public bool IsOffline { get; } = isOffline;

    /// <summary>Verdadeiro quando o tradutor pede um token, e o enviado falta ou está errado.</summary>
    public bool IsTokenRejected { get; init; }
}
