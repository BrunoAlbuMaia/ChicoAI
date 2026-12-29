using ChicoAI.App.Services;

namespace ChicoAI.Tests;

internal sealed class FakeClockWatcher : IClockWatcher
{
    public event EventHandler? Jumped;

    public void Jump() => Jumped?.Invoke(this, EventArgs.Empty);
}
