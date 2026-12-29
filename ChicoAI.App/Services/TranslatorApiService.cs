using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Pede as traduções à ChicoAPI.</summary>
public sealed class TranslatorApiService : ITranslatorService, IDisposable
{
    private const string Route = "v1/translations";
    private const string TokenScheme = "Bearer";
    private const string AiKeyHeader = "X-AI-Key";
    private const string AiEngine = "ai";
    private const string PortugueseCode = "pt";
    private const string EnglishCode = "en";

    // Um texto do tamanho máximo leva vários segundos só no processador.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _client;
    private readonly ISettingsManager _settingsManager;

    public TranslatorApiService(HttpMessageHandler handler, ISettingsManager settingsManager)
    {
        _client = new HttpClient(handler) { Timeout = Timeout };
        _settingsManager = settingsManager;
    }

    public async Task<Translation> TranslateAsync(string text, Language source, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = CreateRequest(text, source);
            using HttpResponseMessage response = await _client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            Response? body = await response.Content.ReadFromJsonAsync<Response>(cancellationToken);
            return body is { Translation: not null }
                ? new Translation(body.Translation, LanguageOf(body.Source), LanguageOf(body.Target))
                {
                    ByAi = body.Engine is AiEngine,
                    AiProblem = ProblemOf(body.Warning)
                }
                : throw new JsonException("A resposta veio sem a tradução.");
        }
        catch (HttpRequestException error)
        {
            bool isOffline = error.HttpRequestError is HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError;
            throw new TranslationException(isOffline, error)
            {
                IsTokenRejected = error.StatusCode is HttpStatusCode.Unauthorized
            };
        }
        catch (JsonException error)
        {
            throw new TranslationException(isOffline: false, error);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            // Ninguém cancelou: o tempo de espera é que acabou.
            throw new TranslationException(isOffline: false, error);
        }
    }

    public void Dispose() => _client.Dispose();

    // As configurações são lidas a cada pedido, para uma mudança valer sem reiniciar o Chico.
    private HttpRequestMessage CreateRequest(string text, Language source)
    {
        AppSettings settings = _settingsManager.Current;
        bool usesAi = settings.AiKey.Length > 0;
        var body = new Request(text, CodeOf(source), usesAi ? settings.AiModel : AppSettings.DefaultAiModel);
        var request = new HttpRequestMessage(HttpMethod.Post, $"{settings.ApiAddress.TrimEnd('/')}/{Route}")
        {
            Content = JsonContent.Create(body)
        };

        if (settings.ApiToken.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(TokenScheme, settings.ApiToken);
        }

        if (usesAi)
        {
            request.Headers.Add(AiKeyHeader, settings.AiKey);
        }

        return request;
    }

    private static string CodeOf(Language language) =>
        language is Language.Portuguese ? PortugueseCode : EnglishCode;

    private static Language LanguageOf(string? code) => code switch
    {
        PortugueseCode => Language.Portuguese,
        EnglishCode => Language.English,
        _ => throw new JsonException("A resposta veio com um idioma desconhecido.")
    };

    private static AiProblem? ProblemOf(string? warning) => warning switch
    {
        null => null,
        "ai_key_refused" => AiProblem.KeyRefused,
        "ai_no_credit" => AiProblem.NoCredit,
        "ai_model_not_found" => AiProblem.ModelNotFound,
        "ai_rate_limited" => AiProblem.RateLimited,
        // Uma API mais nova pode ter motivos que este Chico não conhece.
        _ => AiProblem.Unavailable
    };

    private sealed record Request(string Text, string Source, string Model);

    private sealed record Response(string? Translation, string? Source, string? Target, string? Engine, string? Warning);
}
