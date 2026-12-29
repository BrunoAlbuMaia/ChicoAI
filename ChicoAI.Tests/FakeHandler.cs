using System.Net;
using System.Net.Http;
using System.Text;

namespace ChicoAI.Tests;

/// <summary>Fica no lugar da rede: guarda o último pedido e dá a resposta combinada.</summary>
internal sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
{
    public string? Target { get; private set; }

    public string? Body { get; private set; }

    public string? Authorization { get; private set; }

    public string? AiKey { get; private set; }

    public static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Target = $"{request.Method} {request.RequestUri}";
        Authorization = request.Headers.Authorization?.ToString();
        AiKey = request.Headers.TryGetValues("X-AI-Key", out IEnumerable<string>? keys) ? keys.Single() : null;
        Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        return reply(request);
    }
}
