using System.Collections.Concurrent;

namespace ChicoAI.Tests;

/// <summary>
/// Faz o papel da thread da tela do WPF: o que continua depois de um await espera a vez e roda na thread do teste.
/// Sem isso, rodaria em outra thread, no meio das conferências, e o resultado dependeria da sorte.
/// </summary>
internal sealed class ScreenThread : SynchronizationContext
{
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _waiting = [];

    public override void Post(SendOrPostCallback d, object? state) => _waiting.Add((d, state));

    /// <summary>Roda o que está esperando até a condição valer.</summary>
    public void RunUntil(Func<bool> condition)
    {
        while (!condition())
        {
            // Só chega ao limite quando a condição nunca vai valer.
            Assert.True(_waiting.TryTake(out var next, TimeSpan.FromSeconds(30)), "Nada mais a rodar, e a condição não valeu.");
            next.Callback(next.State);
        }
    }
}
