using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Faz o papel do outro programa, com um texto selecionado.</summary>
internal sealed class FakeSelectedText : ISelectedText
{
    /// <summary>O texto selecionado, ou nulo se não há nenhum.</summary>
    public string? Text { get; set; }

    /// <summary>Verdadeiro quando a pessoa mudou de janela ou de seleção durante a tradução.</summary>
    public bool HasMoved { get; set; }

    public int ReplaceCount { get; private set; }

    public Task<TextSelection?> ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Text is null ? null : new TextSelection(Text, 1));

    public Task<bool> ReplaceAsync(TextSelection selection, string text, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ReplaceCount++;

        if (!HasMoved)
        {
            Text = text;
        }

        return Task.FromResult(!HasMoved);
    }
}
