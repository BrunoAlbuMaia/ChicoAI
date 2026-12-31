using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class InactivityTimerTests
{
    [Fact]
    public void Elapsed_IsRaised_AfterTimeout()
    {
        RunWithoutSynchronizationContext(() =>
        {
            using var inactivityTimer = new InactivityTimer();
            using var signal = new ManualResetEventSlim();
            inactivityTimer.Elapsed += (_, _) => signal.Set();

            inactivityTimer.Restart(TimeSpan.FromMilliseconds(50));

            // Folgado, para um computador ocupado. Quando dá certo, não espera por isso.
            Assert.True(signal.Wait(TimeSpan.FromSeconds(30)));
        });
    }

    [Fact]
    public void Stop_CancelsElapsed()
    {
        RunWithoutSynchronizationContext(() =>
        {
            using var inactivityTimer = new InactivityTimer();
            using var signal = new ManualResetEventSlim();
            inactivityTimer.Elapsed += (_, _) => signal.Set();

            inactivityTimer.Restart(TimeSpan.FromMilliseconds(50));
            inactivityTimer.Stop();

            Assert.False(signal.Wait(TimeSpan.FromMilliseconds(200)));
        });
    }

    [Fact]
    public void Restart_DiscardsOldElapsed()
    {
        RunWithoutSynchronizationContext(() =>
        {
            using var inactivityTimer = new InactivityTimer();
            using var signal = new ManualResetEventSlim();
            inactivityTimer.Elapsed += (_, _) => signal.Set();

            inactivityTimer.Restart(TimeSpan.FromMilliseconds(80));
            inactivityTimer.Restart(TimeSpan.FromHours(1));

            // O aviso antigo dispararia aos 80ms; a nova contagem ainda não terminou.
            Assert.False(signal.Wait(TimeSpan.FromMilliseconds(200)));
        });
    }

    [Fact]
    public void Dispose_DoesNotRaise_PendingElapsed()
    {
        RunWithoutSynchronizationContext(() =>
        {
            bool notified = false;
            var inactivityTimer = new InactivityTimer();
            inactivityTimer.Elapsed += (_, _) => notified = true;

            inactivityTimer.Restart(TimeSpan.FromMilliseconds(50));
            inactivityTimer.Dispose();
            Thread.Sleep(200);

            Assert.False(notified);
        });
    }

    private static void RunWithoutSynchronizationContext(Action action)
    {
        SynchronizationContext? previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);

        try
        {
            action();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }
}
