using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Quem responde às mensagens.</summary>
public interface IChatService
{
    /// <summary>Responde à última mensagem da conversa. O texto chega em pedaços, na ordem de leitura.</summary>
    IAsyncEnumerable<string> ReplyAsync(IReadOnlyList<ChatMessage> conversation, CancellationToken cancellationToken);
}
