using System.Globalization;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda o lembrete que está sendo escrito, diz se ele já pode ser criado e mostra os já marcados.</summary>
public sealed partial class ReminderViewModel : ObservableObject, IDisposable
{
    /// <summary>O que cabe no alerta, em letras.</summary>
    public const int MaxTextLength = 140;

    private const int TomorrowHour = 9;
    private const string DateFormat = "d/M/yyyy";
    private const string TimeFormat = "H:mm";
    private const string InvalidTimeMessage = "Escreva a data como 30/12/2026 e a hora como 15:00.";
    private const string PastTimeMessage = "Esse horário já passou.";
    private const string SaveFailedMessage = "Não consegui gravar no computador. Esta mudança se perde se o Chico fechar.";

    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    private readonly IReminderService _reminders;
    private readonly TimeProvider _time;

    public ReminderViewModel(IReminderService reminders, TimeProvider time)
    {
        _time = time;
        _reminders = reminders;
        _reminders.Changed += OnRemindersChanged;
        RefreshList();
    }

    /// <summary>Ocorre quando o lembrete foi criado e gravado.</summary>
    public event EventHandler? Created;

    public IReadOnlyList<Choice<ReminderTimeOption>> TimeOptions { get; } =
    [
        new("10 min", ReminderTimeOption.TenMinutes),
        new("1 hora", ReminderTimeOption.OneHour),
        new("Amanhã", ReminderTimeOption.Tomorrow),
        new("Escolher", ReminderTimeOption.Custom)
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWriting))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial string Text { get; set; } = "";

    /// <summary>Verdadeiro com algum texto no campo.</summary>
    public bool IsWriting => Text.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomTime), nameof(TimeNote))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial ReminderTimeOption When { get; set; }

    /// <summary>Verdadeiro quando a pessoa escreve a data e a hora.</summary>
    public bool IsCustomTime => When is ReminderTimeOption.Custom;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TimeNote))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial string CustomDate { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TimeNote))]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial string CustomTime { get; set; } = "";

    /// <summary>A hora de Amanhã ou o que há de errado na data escrita. Vazio quando não há o que dizer.</summary>
    public string TimeNote => When switch
    {
        ReminderTimeOption.Tomorrow => $"Amanhã, às {TomorrowHour}h.",
        ReminderTimeOption.Custom when FindDueTime() is null => InvalidTimeMessage,
        ReminderTimeOption.Custom when FindDueTime() <= _time.GetUtcNow() => PastTimeMessage,
        _ => ""
    };

    /// <summary>Os lembretes que ainda vão avisar, do mais próximo ao mais distante.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasScheduled))]
    public partial IReadOnlyList<ReminderItem> Scheduled { get; private set; } = [];

    public bool HasScheduled => Scheduled.Count > 0;

    /// <summary>O aviso de que a última mudança não foi gravada. Vazio quando foi.</summary>
    [ObservableProperty]
    public partial string SaveNote { get; private set; } = "";

    private bool CanCreate => !string.IsNullOrWhiteSpace(Text) && FindDueTime() > _time.GetUtcNow();

    partial void OnWhenChanged(ReminderTimeOption value)
    {
        // Um ponto de partida é mais fácil de corrigir do que dois campos vazios.
        if (value is ReminderTimeOption.Custom && CustomDate.Length == 0 && CustomTime.Length == 0)
        {
            DateTimeOffset suggestion = _time.GetLocalNow() + OneHour;
            CustomDate = suggestion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            CustomTime = suggestion.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }

    public void Dispose() => _reminders.Changed -= OnRemindersChanged;

    /// <summary>Escreve a lista de novo. Vale chamar ao abrir a tela, porque "Amanhã" vira "Hoje" sozinho.</summary>
    [RelayCommand]
    private void RefreshList()
    {
        Scheduled = [.. _reminders.Reminders
            .Where(reminder => reminder.Status is ReminderStatus.Waiting)
            .OrderBy(reminder => reminder.DueAt)
            .Select(reminder => new ReminderItem(reminder.Id, reminder.Text, ReminderTimeText.For(reminder.DueAt, _time)))];
        SaveNote = _reminders.SaveFailed ? SaveFailedMessage : "";
    }

    [RelayCommand]
    private void Delete(ReminderItem item) => _reminders.Complete(item.Id);

    private void OnRemindersChanged(object? sender, EventArgs e) => RefreshList();

    [RelayCommand(CanExecute = nameof(CanCreate))]
    private void Create()
    {
        // O relógio andou desde que o botão foi ligado: a hora escolhida pode ter passado.
        if (FindDueTime() is not { } dueAt || dueAt <= _time.GetUtcNow())
        {
            OnPropertyChanged(nameof(TimeNote));
            CreateCommand.NotifyCanExecuteChanged();
            return;
        }

        _reminders.Add(Text.Trim(), dueAt);

        Text = "";
        When = ReminderTimeOption.TenMinutes;
        CustomDate = "";
        CustomTime = "";

        // Sem gravar, a tela continua aberta, para a pessoa ler o aviso.
        if (!_reminders.SaveFailed)
        {
            Created?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>A hora escolhida, ou nulo se a data escrita não for válida.</summary>
    private DateTimeOffset? FindDueTime() => When switch
    {
        ReminderTimeOption.TenMinutes => _time.GetUtcNow() + TenMinutes,
        ReminderTimeOption.OneHour => _time.GetUtcNow() + OneHour,
        ReminderTimeOption.Tomorrow => ToLocalTime(_time.GetLocalNow().Date.AddDays(1).AddHours(TomorrowHour)),
        _ => ParseCustomTime()
    };

    private DateTimeOffset? ParseCustomTime()
    {
        bool isValid = DateTime.TryParseExact(
            $"{CustomDate.Trim()} {CustomTime.Trim()}",
            $"{DateFormat} {TimeFormat}",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime local);

        // O calendário vai do ano 1 ao 9999, e nas pontas a conversão de fuso não cabe.
        return isValid && local.Year is > 1 and < 9999 ? ToLocalTime(local) : null;
    }

    private DateTimeOffset ToLocalTime(DateTime local) => new(local, _time.LocalTimeZone.GetUtcOffset(local));
}
