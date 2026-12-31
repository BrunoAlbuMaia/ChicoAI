using System.Globalization;
using System.Text;

namespace ChicoAI.App.Services;

/// <summary>Separa um texto em palavras simples, para comparar o que foi falado com o que está escrito.</summary>
public static class SpokenWords
{
    /// <summary>As palavras em minúsculas, sem acentos nem pontuação. "Olá, Chico!" vira "ola" e "chico".</summary>
    public static string[] Split(string text)
    {
        var plain = new StringBuilder(text.Length);

        // Na forma D, o acento é um caractere separado da letra.
        foreach (char character in text.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(character))
            {
                plain.Append(char.ToLowerInvariant(character));
            }
            else if (char.GetUnicodeCategory(character) is not UnicodeCategory.NonSpacingMark)
            {
                plain.Append(' ');
            }
        }

        return plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
