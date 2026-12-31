using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>O texto selecionado no programa que está na frente.</summary>
/// <remarks>O que estava na área de transferência volta depois de cada uso.</remarks>
public interface ISelectedText
{
    /// <summary>Lê o texto. Devolve nulo se nada estiver selecionado ou se o programa não deixar.</summary>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou.</exception>
    Task<TextSelection?> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Troca o texto lido por outro. Devolve falso, sem mexer em nada, se a pessoa mudou de janela ou de seleção.
    /// </summary>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou antes da troca.</exception>
    Task<bool> ReplaceAsync(TextSelection selection, string text, CancellationToken cancellationToken);
}
