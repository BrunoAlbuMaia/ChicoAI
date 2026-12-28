namespace ChicoAI.App.Services;

/// <summary>Garante um só Chico por vez. O segundo avisa o primeiro, que decide o que fazer.</summary>
public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _signal;
    private RegisteredWaitHandle? _waitRegistration;

    public SingleInstance(string name)
    {
        // O Windows guarda o aviso pelo nome: só o primeiro programa a pedi-lo o cria.
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}", out bool created);
        IsFirst = created;
    }

    public bool IsFirst { get; }

    public void NotifyFirst() => _signal.Set();

    /// <summary>Chama a ação, em outra thread, sempre que alguém tentar abrir outro Chico.</summary>
    public void OnAnotherOpened(Action action) =>
        _waitRegistration = ThreadPool.RegisterWaitForSingleObject(
            _signal, (_, _) => action(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _waitRegistration?.Unregister(null);
        _signal.Dispose();
    }
}
