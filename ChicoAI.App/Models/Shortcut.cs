namespace ChicoAI.App.Models;

/// <summary>Um atalho do teclado.</summary>
/// <param name="Name">O que ele faz, em poucas palavras.</param>
/// <param name="Help">A explicação completa.</param>
/// <param name="Modifier">A tecla que fica apertada, com o nome que o Windows dá. "None" quando não há.</param>
/// <param name="Key">A outra tecla, também com o nome do Windows.</param>
public sealed record Shortcut(string Name, string Help, string Modifier, string Key);
