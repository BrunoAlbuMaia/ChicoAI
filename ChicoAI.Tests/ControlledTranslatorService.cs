using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Guarda cada pedido e só responde quando o teste manda.</summary>
internal sealed class ControlledTranslatorService : ITranslatorService
{
    public List<(string Text, Language Source, TaskCompletionSource<Translation> Reply)> Requests { get; } = [];

    public Task<Translation> TranslateAsync(string text, Language source, CancellationToken cancellationToken)
    {
        var reply = new TaskCompletionSource<Translation>();
        Requests.Add((text, source, reply));
        return reply.Task.WaitAsync(cancellationToken);
    }
}
