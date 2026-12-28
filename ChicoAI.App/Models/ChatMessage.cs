using CommunityToolkit.Mvvm.ComponentModel;

namespace ChicoAI.App.Models;

/// <summary>Uma mensagem da conversa.</summary>
/// <remarks>Avisa quando o texto muda, porque a resposta do Chico chega aos poucos.</remarks>
public sealed partial class ChatMessage(MessageAuthor author, string text, DateTime sentAt) : ObservableObject
{
    public MessageAuthor Author { get; } = author;

    public DateTime SentAt { get; } = sentAt;

    [ObservableProperty]
    public partial string Text { get; set; } = text;
}
