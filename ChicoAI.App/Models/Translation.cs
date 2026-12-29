namespace ChicoAI.App.Models;

/// <summary>Um texto traduzido, com o idioma em que estava e o idioma em que ficou.</summary>
public sealed record Translation(string Text, Language Source, Language Target);
