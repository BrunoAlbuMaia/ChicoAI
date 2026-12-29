using System.Net.Http;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Pede as traduções à ChicoAPI.</summary>
public sealed class TranslatorApiService(ChicoApiClient client, ISettingsManager settingsManager) : ITranslatorService
{
    private const string Route = "v1/translations";
    private const string AiEngine = "ai";
    private const string PortugueseCode = "pt";
    private const string EnglishCode = "en";

    public async Task<Translation> TranslateAsync(string text, Language source, CancellationToken cancellationToken)
    {
        // Sem a chave, o modelo não é usado, e um nome estranho não deve atrapalhar a tradução.
        AppSettings settings = settingsManager.Current;
        string model = settings.AiKey.Length > 0 ? settings.AiModel : AppSettings.DefaultAiModel;

        Response body = await client.SendAsync<Response>(
            HttpMethod.Post, Route, new Request(text, CodeOf(source), model), cancellationToken);

        if (body.Translation is null
            || LanguageOf(body.Source) is not { } from
            || LanguageOf(body.Target) is not { } to)
        {
            throw new ChicoApiException(isOffline: false);
        }

        return new Translation(body.Translation, from, to)
        {
            ByAi = body.Engine is AiEngine,
            AiProblem = ProblemOf(body.Warning)
        };
    }

    private static string CodeOf(Language language) =>
        language is Language.Portuguese ? PortugueseCode : EnglishCode;

    private static Language? LanguageOf(string? code) => code switch
    {
        PortugueseCode => Language.Portuguese,
        EnglishCode => Language.English,
        _ => null
    };

    private static AiProblem? ProblemOf(string? warning) => warning switch
    {
        null => null,
        "ai_key_refused" => AiProblem.KeyRefused,
        "ai_no_credit" => AiProblem.NoCredit,
        "ai_model_not_found" => AiProblem.ModelNotFound,
        "ai_rate_limited" => AiProblem.RateLimited,
        "ai_limit_reached" => AiProblem.LimitReached,
        "ai_usage_unavailable" => AiProblem.UsageUnavailable,
        // Uma API mais nova pode ter motivos que este Chico não conhece.
        _ => AiProblem.Unavailable
    };

    private sealed record Request(string Text, string Source, string Model);

    private sealed record Response(string? Translation, string? Source, string? Target, string? Engine, string? Warning);
}
