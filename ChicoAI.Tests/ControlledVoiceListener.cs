using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Um ouvinte que só entende algo quando o teste manda.</summary>
internal sealed class ControlledVoiceListener : IVoiceCommandListener
{
    private TaskCompletionSource<VoiceResult> _result = new();

    public event EventHandler? StoppedListening;

    public int ListenCount { get; private set; }

    public Task<VoiceResult> ListenAsync(CancellationToken cancellation)
    {
        ListenCount++;
        _result = new TaskCompletionSource<VoiceResult>();
        return _result.Task.WaitAsync(cancellation);
    }

    /// <summary>O microfone fecha, e o app ainda não foi achado.</summary>
    public void StopListening() => StoppedListening?.Invoke(this, EventArgs.Empty);

    public void Finish(VoiceOutcome outcome, string heard = "", params AppEntry[] apps) =>
        _result.SetResult(new VoiceResult(outcome, heard, apps));
}
