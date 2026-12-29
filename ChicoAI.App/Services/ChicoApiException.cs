namespace ChicoAI.App.Services;

/// <summary>Um pedido à ChicoAPI não deu certo.</summary>
public sealed class ChicoApiException(bool isOffline, Exception? cause = null)
    : Exception("O pedido à ChicoAPI não deu certo.", cause)
{
    /// <summary>Verdadeiro quando ela nem atendeu, por estar desligada ou em outro endereço.</summary>
    public bool IsOffline { get; } = isOffline;

    /// <summary>Verdadeiro quando ela pede um token, e o enviado falta ou está errado.</summary>
    public bool IsTokenRejected { get; init; }

    /// <summary>Verdadeiro quando ela atendeu, mas o que foi pedido está fora do ar.</summary>
    public bool IsUnavailable { get; init; }

    /// <summary>Verdadeiro quando ela não conhece o pedido, por ser antiga ou o endereço ser de outra coisa.</summary>
    public bool IsNotFound { get; init; }
}
