using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Quem sabe quanto a chave de IA em uso gastou no mês e guarda o limite dela.</summary>
public interface IAiSpendingService
{
    /// <summary>Busca o gasto do mês atual.</summary>
    /// <exception cref="ChicoApiException">Não foi possível buscar.</exception>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou.</exception>
    Task<AiSpending> GetCurrentMonthAsync(CancellationToken cancellationToken);

    /// <summary>Muda o limite por mês, que vale na hora, e devolve o gasto já com ele.</summary>
    /// <exception cref="ChicoApiException">Não houve confirmação da mudança.</exception>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou.</exception>
    Task<AiSpending> ChangeLimitAsync(decimal limit, CancellationToken cancellationToken);
}
