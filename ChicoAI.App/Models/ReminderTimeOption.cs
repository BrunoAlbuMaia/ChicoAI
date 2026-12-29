namespace ChicoAI.App.Models;

/// <summary>As respostas possíveis para "Quando?".</summary>
public enum ReminderTimeOption
{
    TenMinutes,
    OneHour,

    /// <summary>Amanhã, às 9h.</summary>
    Tomorrow,

    /// <summary>A data e a hora que a pessoa escrever.</summary>
    Custom
}
