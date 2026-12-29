using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Faz os pedidos à ChicoAPI, com o endereço, o token e a chave de IA em uso.</summary>
public sealed class ChicoApiClient : IDisposable
{
    private const string TokenScheme = "Bearer";
    private const string AiKeyHeader = "X-AI-Key";

    // Um texto do tamanho máximo leva vários segundos só no processador.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _client;
    private readonly ISettingsManager _settingsManager;

    public ChicoApiClient(HttpMessageHandler handler, ISettingsManager settingsManager)
    {
        _client = new HttpClient(handler) { Timeout = Timeout };
        _settingsManager = settingsManager;
    }

    /// <summary>Envia o pedido e lê a resposta. Sem <paramref name="body"/>, vai só o endereço.</summary>
    /// <exception cref="ChicoApiException">O pedido falhou, ou a resposta não veio como esperado.</exception>
    /// <exception cref="OperationCanceledException">Quem pediu cancelou.</exception>
    public async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method, string route, object? body, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = CreateRequest(method, route, body);
            using HttpResponseMessage response = await _client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken)
                ?? throw new JsonException("A resposta veio vazia.");
        }
        catch (HttpRequestException error)
        {
            bool isOffline = error.HttpRequestError is HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError;
            throw new ChicoApiException(isOffline, error)
            {
                IsTokenRejected = error.StatusCode is HttpStatusCode.Unauthorized,
                IsUnavailable = error.StatusCode is HttpStatusCode.ServiceUnavailable,
                IsNotFound = error.StatusCode is HttpStatusCode.NotFound
            };
        }
        catch (JsonException error)
        {
            throw new ChicoApiException(isOffline: false, error);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            // Ninguém cancelou: o tempo de espera é que acabou.
            throw new ChicoApiException(isOffline: false, error);
        }
    }

    public void Dispose() => _client.Dispose();

    // As configurações são lidas a cada pedido, para uma mudança valer sem reiniciar o Chico.
    private HttpRequestMessage CreateRequest(HttpMethod method, string route, object? body)
    {
        AppSettings settings = _settingsManager.Current;
        var request = new HttpRequestMessage(method, $"{settings.ApiAddress.TrimEnd('/')}/{route}")
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType())
        };

        if (settings.ApiToken.Length > 0)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(TokenScheme, settings.ApiToken);
        }

        if (settings.AiKey.Length > 0)
        {
            request.Headers.Add(AiKeyHeader, settings.AiKey);
        }

        return request;
    }
}
