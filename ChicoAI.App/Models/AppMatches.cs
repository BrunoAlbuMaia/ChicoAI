namespace ChicoAI.App.Models;

/// <summary>Os apps que combinam com um nome falado.</summary>
/// <param name="Apps">Do mais parecido ao menos parecido. Vazia se nenhum combina.</param>
/// <param name="IsCertain">Verdadeiro quando o primeiro pode ser aberto sem perguntar.</param>
public sealed record AppMatches(IReadOnlyList<AppEntry> Apps, bool IsCertain);
