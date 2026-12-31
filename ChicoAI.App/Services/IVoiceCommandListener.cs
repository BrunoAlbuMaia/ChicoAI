using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Ouve um pedido falado.</summary>
public interface IVoiceCommandListener
{
    /// <summary>Ocorre quando o microfone já fechou e falta só achar o app.</summary>
    event EventHandler? StoppedListening;

    /// <summary>Abre o microfone, ouve uma frase, fecha o microfone e diz qual app foi pedido. Não abre o app.</summary>
    /// <exception cref="OperationCanceledException">Foi cancelado. O microfone já está fechado.</exception>
    Task<VoiceResult> ListenAsync(CancellationToken cancellation);
}
