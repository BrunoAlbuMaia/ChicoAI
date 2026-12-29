using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda os lembretes que esperam resposta e mostra um de cada vez.</summary>
public sealed partial class AlertViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan SnoozeTime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(30);

    // Por quanto tempo depois da hora marcada ainda é "agora".
    private static readonly TimeSpan NowTolerance = TimeSpan.FromMinutes(1);

    private readonly IReminderService _reminders;
    private readonly IReminderSound _sound;
    private readonly ISettingsManager _settingsManager;
    private readonly TimeProvider _time;
    private readonly Queue<Reminder> _next = new();

    public AlertViewModel(
        IReminderService reminders, IReminderSound sound, ISettingsManager settingsManager, TimeProvider time)
    {
        _sound = sound;
        _settingsManager = settingsManager;
        _time = time;
        _reminders = reminders;
        _reminders.Due += OnReminderDue;
    }

    /// <summary>Ocorre quando chega a hora de um lembrete.</summary>
    public event EventHandler? Arrived;

    /// <summary>Ocorre quando o alerta ficou na tela sem resposta por tempo demais.</summary>
    public event EventHandler? Unanswered;

    /// <summary>O lembrete que espera resposta, ou nulo.</summary>
    [ObservableProperty]
    public partial Reminder? Current { get; private set; }

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    public void Dispose()
    {
        _reminders.Due -= OnReminderDue;
        WaitForAnswerCommand.Cancel();
    }

    [RelayCommand]
    private void Snooze()
    {
        if (Current is { } reminder)
        {
            _reminders.Snooze(reminder.Id, SnoozeTime);
            ShowNext();
        }
    }

    [RelayCommand]
    private void Complete()
    {
        if (Current is { } reminder)
        {
            _reminders.Complete(reminder.Id);
            ShowNext();
        }
    }

    /// <summary>Conta o tempo do alerta na tela. Chamar de novo recomeça, e cancelar para.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task WaitForAnswerAsync(CancellationToken cancellation)
    {
        UpdateTitle();

        try
        {
            await Task.Delay(AnswerTime, _time, cancellation);
        }
        catch (OperationCanceledException)
        {
            // A pessoa respondeu ou fechou o alerta.
            return;
        }

        // A resposta pode ter chegado junto com o fim do tempo.
        if (!cancellation.IsCancellationRequested)
        {
            Unanswered?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateTitle()
    {
        if (Current is { } reminder)
        {
            bool isNow = _time.GetUtcNow() - reminder.DueAt < NowTolerance;
            Title = isNow ? "Lembrete · agora" : $"Lembrete atrasado · {ReminderTimeText.For(reminder.DueAt, _time)}";
        }
    }

    private void OnReminderDue(object? sender, Reminder reminder)
    {
        if (Current is null)
        {
            Current = reminder;
        }
        else
        {
            _next.Enqueue(reminder);
        }

        if (_settingsManager.Current.ReminderSound)
        {
            _sound.Play();
        }

        Arrived?.Invoke(this, EventArgs.Empty);
    }

    private void ShowNext() => Current = _next.TryDequeue(out Reminder? next) ? next : null;
}
