using System.IO;
using System.Security;
using System.Text.Json;

namespace ChicoAI.App.Services;

/// <summary>Lê e grava uma lista em um arquivo JSON, sem nunca perder o que já estava nele.</summary>
internal sealed class JsonListFile<T>(string filePath) where T : class
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    // Falso quando há um arquivo que não deu para ler nem copiar: gravar por cima perderia o que há nele.
    private bool _canReplaceFile = true;

    /// <summary>Lê os itens. Um arquivo que não se entende é copiado ao lado, com ".ilegivel" no nome.</summary>
    public IReadOnlyList<T> Load()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return [];
            }

            // O arquivo pode ter sido editado à mão e trazer itens nulos.
            T?[] items = JsonSerializer.Deserialize<T?[]>(File.ReadAllText(filePath), Options) ?? [];
            return [.. items.OfType<T>()];
        }
        catch (JsonException)
        {
            _canReplaceFile = TryKeepCopy();
            return [];
        }
        catch (Exception error) when (IsFileError(error))
        {
            _canReplaceFile = false;
            return [];
        }
    }

    /// <returns>Falso se não foi possível gravar.</returns>
    public bool Save(IEnumerable<T> items)
    {
        if (!_canReplaceFile)
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            // Escreve ao lado e troca no fim, para uma queda de energia não deixar o arquivo pela metade.
            string temporaryFile = filePath + ".tmp";
            File.WriteAllText(temporaryFile, JsonSerializer.Serialize(items, Options));
            File.Move(temporaryFile, filePath, overwrite: true);
            return true;
        }
        catch (Exception error) when (IsFileError(error))
        {
            return false;
        }
    }

    private static bool IsFileError(Exception error) =>
        error is IOException or UnauthorizedAccessException or SecurityException;

    private bool TryKeepCopy()
    {
        try
        {
            File.Copy(filePath, filePath + ".ilegivel", overwrite: true);
            return true;
        }
        catch (Exception error) when (IsFileError(error))
        {
            return false;
        }
    }
}
