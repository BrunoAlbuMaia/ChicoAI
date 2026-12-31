namespace ChicoAI.App.Models;

/// <summary>O que o tradutor mostra quando o texto selecionado não foi trocado no lugar.</summary>
/// <param name="Text">O texto original, ou vazio se não havia o que ler.</param>
/// <param name="Source">O idioma do texto original.</param>
/// <param name="Translation">A tradução, ou nulo se não deu para traduzir.</param>
/// <param name="Error">A explicação, ou nulo se deu certo.</param>
/// <param name="IsQuiet">Verdadeiro quando o teclado deve continuar no programa da pessoa.</param>
public sealed record SelectionAnswer(string Text, Language Source, Translation? Translation, string? Error, bool IsQuiet);
