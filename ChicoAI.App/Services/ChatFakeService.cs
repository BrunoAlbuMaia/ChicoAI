using System.Runtime.CompilerServices;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Finge responder, com frases prontas, até a API existir.</summary>
public sealed class ChatFakeService : IChatService
{
    private static readonly TimeSpan ThinkingTime = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan TimeBetweenWords = TimeSpan.FromMilliseconds(45);

    // Todas dizem que são de exemplo, para ninguém achar que já é IA.
    private static readonly string[] Replies =
    [
        "Oi! Ainda estou aprendendo a conversar, então esta é só uma resposta de exemplo.",
        "Boa pergunta! Quando eu tiver uma IA de verdade, vou saber responder. Por enquanto, isto é um exemplo.",
        "Anotado! Quer dizer, de mentirinha: esta resposta também é de exemplo.",
        "Gostei do assunto. Esta é uma resposta de exemplo mais comprida, para mostrar como o texto quebra de linha "
            + "e como a conversa vai rolando sozinha enquanto eu escrevo."
    ];

    private int _nextReply;

    public async IAsyncEnumerable<string> ReplyAsync(
        IReadOnlyList<ChatMessage> conversation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string reply = Replies[_nextReply];
        _nextReply = (_nextReply + 1) % Replies.Length;

        await Task.Delay(ThinkingTime, cancellationToken);

        foreach (string word in reply.Split(' '))
        {
            yield return word + " ";
            await Task.Delay(TimeBetweenWords, cancellationToken);
        }
    }
}
