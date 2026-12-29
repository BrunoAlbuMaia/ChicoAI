using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Quem traduz textos entre português e inglês.</summary>
public interface ITranslatorService
{
    /// <summary>Traduz o texto, que está em <paramref name="source"/>, para o outro idioma.</summary>
    /// <exception cref="TranslationException">Não foi possível traduzir.</exception>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou.</exception>
    Task<Translation> TranslateAsync(string text, Language source, CancellationToken cancellationToken);
}
