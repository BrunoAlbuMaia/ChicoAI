using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Testa o pedido e a resposta sem precisar da ChicoAPI ligada.</summary>
public sealed class TranslatorApiServiceTests
{
    private readonly SettingsManager _settingsManager = new(new FakeStorage());

    private const string Reply = """{"translation":"Olá!","source":"en","target":"pt"}""";

    [Theory]
    [InlineData(Language.Portuguese, "pt")]
    [InlineData(Language.English, "en")]
    public async Task Translate_FollowsTheContract(Language source, string expectedCode)
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, Reply));
        using TranslatorApiService service = Create(handler);

        Translation translation = await service.TranslateAsync("Hi!", source, CancellationToken.None);

        Assert.Equal(new Translation("Olá!", Language.English, Language.Portuguese), translation);
        Assert.Equal("POST http://127.0.0.1:8000/v1/translations", handler.Target);
        using JsonDocument body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("Hi!", body.RootElement.GetProperty("text").GetString());
        Assert.Equal(expectedCode, body.RootElement.GetProperty("source").GetString());
    }

    [Fact]
    public async Task ConnectionChange_IsUsedByTheNextRequest()
    {
        var handler = new FakeHandler(_ => Json(HttpStatusCode.OK, Reply));
        using TranslatorApiService service = Create(handler);

        await service.TranslateAsync("Hi!", Language.English, CancellationToken.None);
        Assert.Null(handler.Authorization);
        Assert.Null(handler.AiKey);

        _settingsManager.Change(new AppSettings { ApiAddress = "https://exemplo.com/chico", ApiToken = "abc" });
        await service.TranslateAsync("Hi!", Language.English, CancellationToken.None);

        Assert.Equal("POST https://exemplo.com/chico/v1/translations", handler.Target);
        Assert.Equal("Bearer abc", handler.Authorization);
    }

    [Fact]
    public async Task AiKey_GoesInTheHeader_WithTheChosenModel()
    {
        var handler = new FakeHandler(_ => Json(
            HttpStatusCode.OK, """{"translation":"Olá!","source":"en","target":"pt","engine":"ai","warning":null}"""));
        using TranslatorApiService service = Create(handler);
        _settingsManager.Change(new AppSettings { AiKey = "chave", AiModel = "outro-modelo" });

        Translation translation = await service.TranslateAsync("Hi!", Language.English, CancellationToken.None);

        Assert.Equal("chave", handler.AiKey);
        Assert.Contains("outro-modelo", handler.Body);
        Assert.DoesNotContain("chave", handler.Body);
        Assert.Equal((true, null), (translation.ByAi, translation.AiProblem));
    }

    [Theory]
    [InlineData("ai_key_refused", AiProblem.KeyRefused)]
    [InlineData("ai_no_credit", AiProblem.NoCredit)]
    [InlineData("ai_model_not_found", AiProblem.ModelNotFound)]
    [InlineData("ai_rate_limited", AiProblem.RateLimited)]
    [InlineData("ai_unavailable", AiProblem.Unavailable)]
    [InlineData("um_motivo_novo", AiProblem.Unavailable)]
    public async Task AiFailure_StillTranslates_AndSaysWhy(string warning, AiProblem expected)
    {
        using TranslatorApiService service = Create(new FakeHandler(_ => Json(
            HttpStatusCode.OK,
            $$"""{"translation":"Olá!","source":"en","target":"pt","engine":"local","warning":"{{warning}}"}""")));

        Translation translation = await service.TranslateAsync("Hi!", Language.English, CancellationToken.None);

        Assert.Equal(("Olá!", false, expected), (translation.Text, translation.ByAi, translation.AiProblem));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, true)]
    [InlineData(HttpStatusCode.Forbidden, false)]
    public async Task OnlyUnauthorized_IsATokenProblem(HttpStatusCode status, bool expected)
    {
        using TranslatorApiService service = Create(new FakeHandler(_ => Json(status, "{}")));

        var error = await Assert.ThrowsAsync<TranslationException>(
            () => service.TranslateAsync("Hi!", Language.English, CancellationToken.None));

        Assert.Equal((expected, false), (error.IsTokenRejected, error.IsOffline));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "isto não é JSON")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, """{"translation":"Hola","source":"en","target":"es"}""")]
    public async Task BadReply_IsAFailure_ButNotOffline(HttpStatusCode status, string body)
    {
        using TranslatorApiService service = Create(new FakeHandler(_ => Json(status, body)));

        var error = await Assert.ThrowsAsync<TranslationException>(
            () => service.TranslateAsync("Hi!", Language.English, CancellationToken.None));

        Assert.False(error.IsOffline);
    }

    [Theory]
    [InlineData(HttpRequestError.ConnectionError)]
    [InlineData(HttpRequestError.NameResolutionError)]
    public async Task NoConnection_IsOffline(HttpRequestError reason)
    {
        using TranslatorApiService service = Create(new FakeHandler(_ => throw new HttpRequestException(reason)));

        var error = await Assert.ThrowsAsync<TranslationException>(
            () => service.TranslateAsync("Hi!", Language.English, CancellationToken.None));

        Assert.True(error.IsOffline);
    }

    [Fact]
    public async Task Timeout_IsAFailure_ButCancellingIsNot()
    {
        using TranslatorApiService service = Create(new FakeHandler(_ => throw new TaskCanceledException()));

        await Assert.ThrowsAsync<TranslationException>(
            () => service.TranslateAsync("Hi!", Language.English, CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.TranslateAsync("Hi!", Language.English, new CancellationToken(canceled: true)));
    }

    private TranslatorApiService Create(HttpMessageHandler handler) => new(handler, _settingsManager);

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public string? Target { get; private set; }

        public string? Body { get; private set; }

        public string? Authorization { get; private set; }

        public string? AiKey { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Target = $"{request.Method} {request.RequestUri}";
            Authorization = request.Headers.Authorization?.ToString();
            AiKey = request.Headers.TryGetValues("X-AI-Key", out IEnumerable<string>? keys) ? keys.Single() : null;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return reply(request);
        }
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
