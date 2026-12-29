using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ChicoAI.App.Models;

/// <summary>As escolhas do usuário. Os valores iniciais são o padrão do Chico.</summary>
/// <remarks>No arquivo, os nomes continuam em português, para não perder o que já foi salvo.</remarks>
public sealed partial record AppSettings
{
    /// <summary>A ChicoAPI neste mesmo computador.</summary>
    public const string DefaultApiAddress = "http://127.0.0.1:8000";

    /// <summary>O mais barato da OpenAI.</summary>
    public const string DefaultAiModel = "gpt-6-luna";

    /// <summary>Zero quer dizer nunca.</summary>
    [JsonPropertyName("MinutosAteDormir")]
    public int SleepAfterMinutes { get; init; } = 2;

    [JsonPropertyName("Piscar")]
    public bool Blink { get; init; } = true;

    [JsonPropertyName("SeguirMouse")]
    public bool FollowMouse { get; init; } = true;

    [JsonPropertyName("Tamanho")]
    public ChicoSize Size { get; init; } = ChicoSize.Medium;

    [JsonPropertyName("DistanciaDoTopo")]
    public double TopOffset { get; init; } = 8;

    [JsonPropertyName("PodeArrastar")]
    public bool CanDrag { get; init; } = true;

    [JsonPropertyName("SempreNoTopo")]
    public bool AlwaysOnTop { get; init; } = true;

    [JsonPropertyName("SomDosLembretes")]
    public bool ReminderSound { get; init; } = true;

    /// <summary>A URL base da ChicoAPI, sem a rota.</summary>
    [JsonPropertyName("EnderecoDaApi")]
    public string ApiAddress { get; init; } = DefaultApiAddress;

    /// <summary>Vazio quando a API não pede token. No arquivo, fica criptografado.</summary>
    [JsonPropertyName("TokenDaApi")]
    public string ApiToken { get; init; } = "";

    /// <summary>A chave da OpenAI da própria pessoa. Vazia, a tradução é sem IA. No arquivo, fica criptografada.</summary>
    [JsonPropertyName("ChaveDaIa")]
    public string AiKey { get; init; } = "";

    [JsonPropertyName("ModeloDaIa")]
    public string AiModel { get; init; } = DefaultAiModel;

    /// <summary>Aceita HTTPS, ou HTTP só neste computador: fora dele, o token e o texto poderiam ser lidos no caminho.</summary>
    public static bool IsValidApiAddress(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        && uri is { UserInfo: "", Query: "", Fragment: "" };

    /// <summary>A mesma regra da ChicoAPI para o nome de um modelo.</summary>
    public static bool IsValidAiModel(string? model) => model is not null && AiModelPattern().IsMatch(model);

    [GeneratedRegex(@"\A[A-Za-z0-9._:-]{1,100}\z")]
    private static partial Regex AiModelPattern();
}
