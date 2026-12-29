namespace ChicoAI.Tests;

/// <summary>Um relógio que só anda quando o teste manda, para não esperar de verdade.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];
    private static readonly DateTimeOffset Start = new(2026, 12, 29, 15, 0, 0, TimeSpan.FromHours(-3));

    private TimeSpan _now;

    // Fixo, para o resultado não depender do computador.
    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Teste", Start.Offset, "Teste", "Teste");

    public override DateTimeOffset GetUtcNow() => (Start + _now).ToUniversalTime();

    public void Advance(TimeSpan time)
    {
        _now += time;

        foreach (ManualTimer timer in _timers.ToArray())
        {
            timer.FireIfDue();
        }
    }

    /// <summary>A hora passa com o computador suspenso: os timers não contam esse tempo.</summary>
    public void AdvanceAsleep(TimeSpan time)
    {
        _now += time;
        _timers.ForEach(timer => timer.Delay(time));
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timer.Change(dueTime, period);
        _timers.Add(timer);
        return timer;
    }

    private sealed class ManualTimer(ManualTimeProvider clock, TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan? _due;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _due = dueTime == Timeout.InfiniteTimeSpan ? null : clock._now + dueTime;
            return true;
        }

        public void Delay(TimeSpan time) => _due += time;

        public void FireIfDue()
        {
            if (_due <= clock._now)
            {
                _due = null;
                callback(state);
            }
        }

        public void Dispose() => _due = null;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
