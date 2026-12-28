namespace ChicoAI.App.Services;

/// <summary>Conta com um timer de disparo único: enquanto espera, não gasta CPU.</summary>
/// <remarks>O aviso volta para o SynchronizationContext capturado na criação, se houver.</remarks>
public sealed class InactivityTimer : IInactivityTimer, IDisposable
{
    private readonly SynchronizationContext? _originContext = SynchronizationContext.Current;
    private readonly Timer _timer;
    private int _currentCount;

    public InactivityTimer()
    {
        _timer = new Timer(_ => OnTimerFired());
    }

    public event EventHandler? Elapsed;

    public void Restart(TimeSpan timeout)
    {
        Interlocked.Increment(ref _currentCount);
        _timer.Change(timeout, Timeout.InfiniteTimeSpan);
    }

    public void Stop()
    {
        Interlocked.Increment(ref _currentCount);
        _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        // Invalida um aviso que já esteja a caminho e solta quem escutava.
        Interlocked.Increment(ref _currentCount);
        Elapsed = null;
        _timer.Dispose();
    }

    private void OnTimerFired()
    {
        int count = Volatile.Read(ref _currentCount);

        // O timer dispara em outra thread, e quem escuta altera a tela.
        if (_originContext is null)
        {
            Notify(count);
        }
        else
        {
            _originContext.Post(_ => Notify(count), null);
        }
    }

    private void Notify(int count)
    {
        // Alguém pode ter reiniciado ou parado enquanto o aviso estava a caminho.
        if (count == Volatile.Read(ref _currentCount))
        {
            Elapsed?.Invoke(this, EventArgs.Empty);
        }
    }
}
