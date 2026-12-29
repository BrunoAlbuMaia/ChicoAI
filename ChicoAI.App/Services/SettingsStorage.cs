using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda as configurações em um arquivo JSON.</summary>
public sealed class SettingsStorage(string filePath, ISecretProtector protector) : ISettingsStorage
{
    private const double MaxTopOffset = 200;
    private const int MaxSleepAfterMinutes = 240;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return new AppSettings();
            }

            string text = File.ReadAllText(filePath);
            return Sanitize(JsonSerializer.Deserialize<AppSettings>(text, Options) ?? new AppSettings());
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or SecurityException)
        {
            // Um arquivo ilegível não pode impedir o Chico de abrir.
            return new AppSettings();
        }
    }

    public bool Save(AppSettings settings)
    {
        try
        {
            string? folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            // Escreve ao lado e troca no fim, para uma queda de energia não deixar o arquivo pela metade.
            string temporaryFile = filePath + ".tmp";
            AppSettings safe = settings with
            {
                ApiToken = protector.Protect(settings.ApiToken),
                AiKey = protector.Protect(settings.AiKey)
            };
            File.WriteAllText(temporaryFile, JsonSerializer.Serialize(safe, Options));
            File.Move(temporaryFile, filePath, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException or CryptographicException)
        {
            return false;
        }
    }

    /// <summary>O arquivo pode ter sido editado à mão, com valores que não fazem sentido.</summary>
    private AppSettings Sanitize(AppSettings loaded) => loaded with
    {
        SleepAfterMinutes = Math.Clamp(loaded.SleepAfterMinutes, 0, MaxSleepAfterMinutes),
        Size = Enum.IsDefined(loaded.Size) ? loaded.Size : ChicoSize.Medium,
        TopOffset = double.IsFinite(loaded.TopOffset)
            ? Math.Clamp(loaded.TopOffset, 0, MaxTopOffset)
            : new AppSettings().TopOffset,
        ApiAddress = AppSettings.IsValidApiAddress(loaded.ApiAddress) ? loaded.ApiAddress : AppSettings.DefaultApiAddress,
        ApiToken = protector.Unprotect(loaded.ApiToken),
        AiKey = protector.Unprotect(loaded.AiKey),
        AiModel = AppSettings.IsValidAiModel(loaded.AiModel) ? loaded.AiModel : AppSettings.DefaultAiModel
    };
}
