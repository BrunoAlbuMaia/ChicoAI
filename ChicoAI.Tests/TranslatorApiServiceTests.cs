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

    [Fact]
    public async Task NoConnection_IsOffline()
    {
        using TranslatorApiService service = Create(new FakeHandler(
            _ => throw new HttpRequestException(HttpRequestError.ConnectionError)));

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

    private static TranslatorApiService Create(HttpMessageHandler handler) =>
        new(handler, new Uri("http://127.0.0.1:8000"));

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public string? Target { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Target = $"{request.Method} {request.RequestUri}";
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return reply(request);
        }
    }
}
