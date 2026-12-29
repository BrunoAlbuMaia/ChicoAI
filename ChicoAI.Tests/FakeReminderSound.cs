using ChicoAI.App.Services;

namespace ChicoAI.Tests;

internal sealed class FakeReminderSound : IReminderSound
{
    public int PlayCount { get; private set; }

    public void Play() => PlayCount++;
}
