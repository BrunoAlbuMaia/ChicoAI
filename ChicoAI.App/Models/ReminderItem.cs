namespace ChicoAI.App.Models;

/// <summary>Uma linha da lista de lembretes, com a hora já escrita para a tela.</summary>
public sealed record ReminderItem(Guid Id, string Text, string Time);
