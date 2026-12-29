using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Pede as traduções à ChicoAPI.</summary>
public sealed class TranslatorApiService : ITranslatorService, IDisposable
{
    private const string Route = "v1/translations";
    private const string PortugueseCode = "pt";
    private const string EnglishCode = "en";

    // Um texto do tamanho máximo leva vários segundos só no processador.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _client;

    public TranslatorApiService(HttpMessageHandler handler, Uri address)
    {
        _client = new HttpClient(handler) { BaseAddress = address, Timeout = Timeout };
    }

    public async Task<Translation> TranslateAsync(string text, Language source, CancellationToken cancellationToken)
    {
        try
        {
            var request = new Request(text, CodeOf(source));
            using HttpResponseMessage response = await _client.PostAsJsonAsync(Route, request, cancellationToken);
            response.EnsureSuccessStatusCode();

            Response? body = await response.Content.ReadFromJsonAsync<Response>(cancellationToken);
            return body is { Translation: not null }
                ? new Translation(body.Translation, LanguageOf(body.Source), LanguageOf(body.Target))
                : throw new JsonException("A resposta veio sem a tradução.");
        }
        catch (HttpRequestException error)
        {
            throw new TranslationException(error.HttpRequestError is HttpRequestError.ConnectionError, error);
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

    private static string CodeOf(Language language) =>
        language is Language.Portuguese ? PortugueseCode : EnglishCode;

    private static Language LanguageOf(string? code) => code switch
    {
        PortugueseCode => Language.Portuguese,
        EnglishCode => Language.English,
        _ => throw new JsonException("A resposta veio com um idioma desconhecido.")
    };

    private sealed record Request(string Text, string Source);

    private sealed record Response(string? Translation, string? Source, string? Target);
}
