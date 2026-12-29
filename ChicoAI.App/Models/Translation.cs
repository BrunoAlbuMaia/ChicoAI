namespace ChicoAI.App.Models;

/// <summary>Um texto traduzido, com o idioma em que estava e o idioma em que ficou.</summary>
public sealed record Translation(string Text, Language Source, Language Target)
{
    /// <summary>Verdadeiro quando foi a IA que traduziu.</summary>
    public bool ByAi { get; init; }

    /// <summary>O que houve com a IA, quando ela foi pedida e falhou.</summary>
    public AiProblem? AiProblem { get; init; }
}
