using System.Globalization;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda o lembrete que está sendo escrito e diz se ele já pode ser criado.</summary>
public sealed partial class ReminderViewModel(IReminderService reminders, TimeProvider time) : ObservableObject
{
    /// <summary>O que cabe no alerta, em letras.</summary>
    public const int MaxTextLength = 140;

    private const int TomorrowHour = 9;
    private const string DateFormat = "d/M/yyyy";
    private const string TimeFormat = "H:mm";
    private const string InvalidTimeMessage = "Escreva a data como 30/12/2026 e a hora como 15:00.";
    private const string PastTimeMessage = "Esse horário já passou.";

    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    /// <summary>Ocorre quando o lembrete foi criado.</summary>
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
        ReminderTimeOption.Custom when FindDueTime() <= time.GetUtcNow() => PastTimeMessage,
        _ => ""
    };

    private bool CanCreate => !string.IsNullOrWhiteSpace(Text) && FindDueTime() > time.GetUtcNow();

    partial void OnWhenChanged(ReminderTimeOption value)
    {
        // Um ponto de partida é mais fácil de corrigir do que dois campos vazios.
        if (value is ReminderTimeOption.Custom && CustomDate.Length == 0 && CustomTime.Length == 0)
        {
            DateTimeOffset suggestion = time.GetLocalNow() + OneHour;
            CustomDate = suggestion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            CustomTime = suggestion.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }

    [RelayCommand(CanExecute = nameof(CanCreate))]
    private void Create()
    {
        // O relógio andou desde que o botão foi ligado: a hora escolhida pode ter passado.
        if (FindDueTime() is not { } dueAt || dueAt <= time.GetUtcNow())
        {
            OnPropertyChanged(nameof(TimeNote));
            CreateCommand.NotifyCanExecuteChanged();
            return;
        }

        reminders.Add(Text.Trim(), dueAt);

        Text = "";
        When = ReminderTimeOption.TenMinutes;
        CustomDate = "";
        CustomTime = "";
        Created?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A hora escolhida, ou nulo se a data escrita não for válida.</summary>
    private DateTimeOffset? FindDueTime() => When switch
    {
        ReminderTimeOption.TenMinutes => time.GetUtcNow() + TenMinutes,
        ReminderTimeOption.OneHour => time.GetUtcNow() + OneHour,
        ReminderTimeOption.Tomorrow => ToLocalTime(time.GetLocalNow().Date.AddDays(1).AddHours(TomorrowHour)),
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

    private DateTimeOffset ToLocalTime(DateTime local) => new(local, time.LocalTimeZone.GetUtcOffset(local));
}
