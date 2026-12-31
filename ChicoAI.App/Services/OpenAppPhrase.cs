namespace ChicoAI.App.Services;

/// <summary>Reconhece um pedido de abrir um app, como "Chico, abre o Spotify".</summary>
public static class OpenAppPhrase
{
    // "Abro" e "abri" são o que o reconhecedor às vezes entende no lugar de "abre o" e "abrir".
    private static readonly HashSet<string> Verbs = ["abre", "abra", "abrir", "abri", "abro"];

    // Só estas podem vir antes do verbo. Com qualquer outra, como em "não abre o Spotify", não é um pedido.
    private static readonly HashSet<string> Openings = ["chico", "oi", "ei", "pode", "por", "favor"];

    private static readonly HashSet<string> BeforeName = ["ai", "la", "o", "a", "os", "as", "um", "uma", "meu", "minha"];

    private static readonly string[][] Endings = [["por", "favor"], ["pra", "mim"], ["para", "mim"], ["ai"]];

    /// <summary>Tira o nome do app da frase.</summary>
    /// <returns>O nome, em minúsculas e sem acentos, ou nulo se a frase não pede para abrir algo.</returns>
    public static string? FindAppName(string phrase)
    {
        string[] words = SpokenWords.Split(phrase);
        int start = Array.FindIndex(words, word => !Openings.Contains(word));

        if (start < 0 || !Verbs.Contains(words[start]))
        {
            return null;
        }

        start++;
        int end = words.Length;

        while (Endings.FirstOrDefault(ending => words.AsSpan(start, end - start).EndsWith(ending)) is { } found)
        {
            end -= found.Length;
        }

        while (start < end && BeforeName.Contains(words[start]))
        {
            start++;
        }

        return start < end ? string.Join(' ', words[start..end]) : null;
    }
}
