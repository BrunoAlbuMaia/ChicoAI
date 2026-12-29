using System.Globalization;

namespace ChicoAI.App.ViewModels;

/// <summary>Escreve a hora de um lembrete como a pessoa diria: "Hoje, 15:00". Igual na lista e no alerta.</summary>
public static class ReminderTimeText
{
    public static string For(DateTimeOffset dueAt, TimeProvider time)
    {
        DateTime local = TimeZoneInfo.ConvertTime(dueAt, time.LocalTimeZone).DateTime;
        DateTime today = time.GetLocalNow().Date;

        string day = (local.Date - today).Days switch
        {
            0 => "Hoje",
            1 => "Amanhã",
            -1 => "Ontem",
            _ => local.ToString(local.Year == today.Year ? "dd/MM" : "dd/MM/yyyy", CultureInfo.InvariantCulture)
        };

        return $"{day}, {local.ToString("H:mm", CultureInfo.InvariantCulture)}";
    }
}
