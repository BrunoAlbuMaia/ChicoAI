using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os lembretes, grava cada mudança e espera o próximo com um único timer, sem conferir a hora.</summary>
/// <remarks>O aviso volta para o SynchronizationContext capturado na criação, e só ali a lista é alterada.</remarks>
public sealed class ReminderService : IReminderService, IDisposable
{
    // Um timer não aceita esperas muito longas. Passado esse tempo, ele só espera de novo.
    private static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);

    private readonly SynchronizationContext? _originContext = SynchronizationContext.Current;
    private readonly List<Reminder> _reminders;
    private readonly IReminderStorage _storage;
    private readonly IClockWatcher _clock;
    private readonly TimeProvider _time;
    private readonly ITimer _timer;

    public ReminderService(IReminderStorage storage, IClockWatcher clock, TimeProvider time)
    {
        _storage = storage;
        _reminders = [.. storage.Load()];
        _time = time;
        _timer = time.CreateTimer(_ => OnTimerFired(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        // O timer não conta o tempo suspenso nem sabe que mudaram a hora.
        _clock = clock;
        _clock.Jumped += OnClockJumped;
        WaitForNext();
    }

    public event EventHandler<Reminder>? Due;

    public event EventHandler? Changed;

    public IReadOnlyList<Reminder> Reminders => _reminders;

    public bool SaveFailed { get; private set; }

    public void Add(string text, DateTimeOffset dueAt)
    {
        _reminders.Add(new Reminder(Guid.NewGuid(), text, dueAt, ReminderStatus.Waiting));
        ApplyChange();
    }

    public void Snooze(Guid id, TimeSpan delay)
    {
        int index = _reminders.FindIndex(reminder => reminder.Id == id);

        if (index >= 0)
        {
            _reminders[index] = _reminders[index] with
            {
                DueAt = _time.GetUtcNow() + delay,
                Status = ReminderStatus.Waiting
            };
            ApplyChange();
        }
    }

    public void Complete(Guid id)
    {
        if (_reminders.RemoveAll(reminder => reminder.Id == id) > 0)
        {
            ApplyChange();
        }
    }

    public void Dispose()
    {
        // Solta quem escutava: um aviso já a caminho não chega a uma tela fechada.
        Due = null;
        Changed = null;
        _clock.Jumped -= OnClockJumped;
        _timer.Dispose();
    }

    private void ApplyChange()
    {
        SaveFailed = !_storage.Save(_reminders);
        WaitForNext();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnClockJumped(object? sender, EventArgs e) => WaitForNext();

    private void OnTimerFired()
    {
        // O timer dispara em outra thread, e quem escuta altera a tela.
        if (_originContext is null)
        {
            RingDue();
        }
        else
        {
            _originContext.Post(_ => RingDue(), null);
        }
    }

    private void RingDue()
    {
        DateTimeOffset now = _time.GetUtcNow();
        List<Reminder> due = [.. _reminders
            .Where(reminder => reminder.Status is ReminderStatus.Waiting && reminder.DueAt <= now)
            .OrderBy(reminder => reminder.DueAt)
            .Select(reminder => reminder with { Status = ReminderStatus.Ringing })];

        foreach (Reminder reminder in due)
        {
            _reminders[_reminders.FindIndex(other => other.Id == reminder.Id)] = reminder;
        }

        // Antes de avisar, porque quem escuta pode marcar outro lembrete.
        // Nada é gravado: se o Chico fechar agora, estes avisam de novo ao abrir.
        WaitForNext();

        if (due.Count > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        foreach (Reminder reminder in due)
        {
            Due?.Invoke(this, reminder);
        }
    }

    private void WaitForNext()
    {
        DateTimeOffset? next = _reminders
            .Where(reminder => reminder.Status is ReminderStatus.Waiting)
            .Min(reminder => (DateTimeOffset?)reminder.DueAt);

        _timer.Change(next is { } dueAt ? WaitUntil(dueAt) : Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    private TimeSpan WaitUntil(DateTimeOffset dueAt)
    {
        TimeSpan wait = dueAt - _time.GetUtcNow();

        if (wait <= TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        // O timer ignora as frações de milissegundo. Sem arredondar para cima, ele acordaria antes da hora.
        return wait < LongestWait ? TimeSpan.FromMilliseconds(Math.Ceiling(wait.TotalMilliseconds)) : LongestWait;
    }
}
