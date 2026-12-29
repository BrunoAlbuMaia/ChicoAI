using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Guarda cada pedido e só responde quando o teste manda. Uma busca não tem limite.</summary>
internal sealed class ControlledAiSpendingService : IAiSpendingService
{
    public List<(decimal? Limit, TaskCompletionSource<AiSpending> Reply)> Requests { get; } = [];

    public Task<AiSpending> GetCurrentMonthAsync(CancellationToken cancellationToken) => Add(null, cancellationToken);

    public Task<AiSpending> ChangeLimitAsync(decimal limit, CancellationToken cancellationToken) =>
        Add(limit, cancellationToken);

    private Task<AiSpending> Add(decimal? limit, CancellationToken cancellationToken)
    {
        var reply = new TaskCompletionSource<AiSpending>();
        Requests.Add((limit, reply));
        return reply.Task.WaitAsync(cancellationToken);
    }
}
