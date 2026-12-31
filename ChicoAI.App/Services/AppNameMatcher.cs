using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Acha o app de que a pessoa falou, mesmo com o nome um pouco errado ou incompleto.</summary>
public static class AppNameMatcher
{
    /// <summary>Quantas opções mostrar na dúvida.</summary>
    public const int MaxOptions = 4;

    /// <summary>A partir daqui, o nome é parecido o bastante. "Navegador" e "Narrador" dão 0,78 e são coisas diferentes.</summary>
    private const double CertainSimilarity = 0.8;

    /// <summary>
    /// Quanto do nome do app um pedaço precisa cobrir. "Edge" cobre 0,31 de "Microsoft Edge". Já "internet" é só uma
    /// palavra solta no nome comprido de uma ferramenta do Windows.
    /// </summary>
    private const double CertainCoverage = 0.3;

    /// <summary>Abaixo disso, nem vale mostrar como opção.</summary>
    private const double OptionSimilarity = 0.5;

    /// <summary>Dois apps com menos que isso de diferença estão empatados.</summary>
    private const double Tie = 0.1;

    /// <summary>Um pedaço igual vale um pouco menos que o nome inteiro igual.</summary>
    private const double PartWeight = 0.95;

    /// <summary>O que se fala, ou o que o reconhecedor ouve, no lugar do nome. Sem espaços nem acentos.</summary>
    private static readonly Dictionary<string, string> Nicknames = new()
    {
        ["zap"] = "whatsapp",
        ["zapzap"] = "whatsapp",
        ["tim"] = "teams",
        ["tims"] = "teams",
        ["times"] = "teams",
        ["ultlook"] = "outlook",
        ["watclook"] = "outlook",
        ["watchlook"] = "outlook",
        ["vscode"] = "visualstudiocode"
    };

    /// <summary>Compara o nome falado com o de cada app.</summary>
    /// <param name="spokenName">O nome, como veio do <see cref="OpenAppPhrase"/>.</param>
    /// <param name="apps">Os apps instalados.</param>
    /// <param name="favorites">Os favoritos, que vencem os empates. Podem não estar entre os instalados.</param>
    public static AppMatches Find(string spokenName, IReadOnlyList<AppEntry> apps, IReadOnlyList<AppEntry> favorites)
    {
        string spoken = string.Concat(SpokenWords.Split(spokenName));

        if (spoken.Length == 0)
        {
            return new AppMatches([], false);
        }

        spoken = Nicknames.GetValueOrDefault(spoken, spoken);

        List<Candidate> candidates = [.. favorites
            .Concat(apps.Where(app => !favorites.Any(app.IsSameApp)))
            .Select((app, index) => Compare(spoken, app, isFavorite: index < favorites.Count))
            .Where(candidate => candidate.Similarity >= OptionSimilarity)
            .OrderByDescending(candidate => candidate.Similarity)

            // "Visual Studio Code" antes de "Blend for Visual Studio".
            .ThenByDescending(candidate => candidate.Name.StartsWith(spoken, StringComparison.Ordinal))];

        if (candidates.Count == 0)
        {
            return new AppMatches([], false);
        }

        List<Candidate> tied = [.. candidates.TakeWhile(
            candidate => candidates[0].Similarity - candidate.Similarity < Tie)];
        Candidate? chosen = candidates[0].IsCertain ? BreakTie(tied) : null;

        IEnumerable<Candidate> ordered = chosen is null
            ? candidates
            : candidates.Where(candidate => candidate != chosen).Prepend(chosen);

        return new AppMatches([.. ordered.Take(MaxOptions).Select(candidate => candidate.App)], chosen is not null);
    }

    /// <summary>Escolhe entre os empatados, ou devolve nulo se só a pessoa pode decidir.</summary>
    private static Candidate? BreakTie(List<Candidate> tied)
    {
        List<Candidate> certain = [.. tied.Where(candidate => candidate.IsCertain)];
        List<Candidate> favorites = [.. certain.Where(candidate => candidate.IsFavorite)];

        // "Outlook" e "Outlook (classic)" são variações: vale o nome mais curto. "Visual Studio Code" e
        // "Visual Studio Insiders" são apps diferentes, e adivinhar abriria o errado.
        return FindShortestVariation(favorites) ?? FindShortestVariation(certain);
    }

    private static Candidate? FindShortestVariation(List<Candidate> candidates)
    {
        Candidate? shortest = candidates.MinBy(candidate => candidate.Name.Length);
        return shortest is not null && candidates.All(candidate => candidate.Name.Contains(shortest.Name))
            ? shortest
            : null;
    }

    private static Candidate Compare(string spoken, AppEntry app, bool isFavorite)
    {
        string[] words = SpokenWords.Split(app.Name);
        string name = string.Concat(words);
        double whole = MeasureSimilarity(spoken, name);
        double best = whole;
        bool isCertain = whole >= CertainSimilarity;

        // Todos os pedaços de palavras seguidas, para "Chrome" achar "Google Chrome".
        for (int first = 0; first < words.Length; first++)
        {
            for (int end = first + 1; end <= words.Length; end++)
            {
                string part = string.Concat(words[first..end]);
                double similarity = MeasureSimilarity(spoken, part);
                best = Math.Max(best, similarity * PartWeight);
                isCertain |= similarity >= CertainSimilarity && part.Length >= name.Length * CertainCoverage;
            }
        }

        return new Candidate(app, name, best, isCertain, isFavorite);
    }

    /// <summary>De 0, nada em comum, a 1, iguais.</summary>
    private static double MeasureSimilarity(string left, string right)
    {
        int longest = Math.Max(left.Length, right.Length);
        return longest == 0 ? 0 : 1 - ((double)CountEdits(left, right) / longest);
    }

    /// <summary>Quantas letras é preciso pôr, tirar ou trocar para um texto virar o outro (distância de Levenshtein).</summary>
    private static int CountEdits(string left, string right)
    {
        int[] previous = [.. Enumerable.Range(0, right.Length + 1)];
        int[] current = new int[right.Length + 1];

        for (int row = 1; row <= left.Length; row++)
        {
            current[0] = row;

            for (int column = 1; column <= right.Length; column++)
            {
                int replaced = previous[column - 1] + (left[row - 1] == right[column - 1] ? 0 : 1);
                current[column] = Math.Min(replaced, Math.Min(previous[column], current[column - 1]) + 1);
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }

    private sealed record Candidate(AppEntry App, string Name, double Similarity, bool IsCertain, bool IsFavorite);
}
