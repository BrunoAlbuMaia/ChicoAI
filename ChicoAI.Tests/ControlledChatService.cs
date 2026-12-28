using System.Runtime.CompilerServices;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Só responde quando o teste manda.</summary>
internal sealed class ControlledChatService : IChatService
{
    private readonly TaskCompletionSource<string[]> _reply = new();

    public int Requests { get; private set; }

    public void Finish(params string[] pieces) => _reply.SetResult(pieces);

    public async IAsyncEnumerable<string> ReplyAsync(
        IReadOnlyList<ChatMessage> conversation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Requests++;

        foreach (string piece in await _reply.Task.WaitAsync(cancellationToken))
        {
            yield return piece;
        }
    }
}
