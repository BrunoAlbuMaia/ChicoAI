using Microsoft.Win32;

namespace ChicoAI.App.Services;

/// <summary>Ouve do Windows a volta da suspensão e a mudança de hora. Nada roda enquanto isso não acontece.</summary>
/// <remarks>O Windows avisa na thread em que esta classe foi criada, a da interface.</remarks>
public sealed class WindowsClockWatcher : IClockWatcher, IDisposable
{
    public WindowsClockWatcher()
    {
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.TimeChanged += OnTimeChanged;
    }

    public event EventHandler? Jumped;

    public void Dispose()
    {
        // São eventos do Windows, que vivem mais que o Chico: sem isto, ele ficaria preso na memória.
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.TimeChanged -= OnTimeChanged;
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Resume)
        {
            Jumped?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnTimeChanged(object? sender, EventArgs e)
    {
        // O fuso também pode ter mudado, e o .NET guarda o antigo.
        TimeZoneInfo.ClearCachedData();
        Jumped?.Invoke(this, EventArgs.Empty);
    }
}
