using System.Net.Http;
using System.Text.Json.Serialization;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Vê os gastos e muda o limite pela ChicoAPI.</summary>
public sealed class AiSpendingApiService(ChicoApiClient client) : IAiSpendingService
{
    private const string Route = "v1/usage";
    private const string LimitRoute = "v1/usage/limit";

    public async Task<AiSpending> GetCurrentMonthAsync(CancellationToken cancellationToken) =>
        ToSpending(await client.SendAsync<Response>(HttpMethod.Get, Route, body: null, cancellationToken));

    public async Task<AiSpending> ChangeLimitAsync(decimal limit, CancellationToken cancellationToken) =>
        ToSpending(await client.SendAsync<Response>(HttpMethod.Put, LimitRoute, new LimitRequest(limit), cancellationToken));

    // As datas já vêm no horário do Brasil, e o fim é o dia 1º seguinte, que não conta.
    private static AiSpending ToSpending(Response body) =>
        new(
            DateOnly.FromDateTime(body.Since.DateTime),
            DateOnly.FromDateTime(body.Until.DateTime).AddDays(-1),
            body.Cost,
            body.Limit,
            body.Remaining)
        {
            IsLimitReached = body.IsLimitReached,
            CallsWithoutCost = body.CallsWithoutCost,
            Features = [.. (body.Features ?? []).Select(item => new FeatureSpending(item.Feature, item.Calls, item.Cost))]
        };

    private sealed record LimitRequest([property: JsonPropertyName("limit_usd")] decimal Limit);

    // O que é obrigatório faz uma API antiga, sem o limite, dar erro em vez de aparecer como zero.
    private sealed class Response
    {
        [JsonPropertyName("since")]
        public required DateTimeOffset Since { get; init; }

        [JsonPropertyName("until")]
        public required DateTimeOffset Until { get; init; }

        [JsonPropertyName("cost_usd")]
        public required decimal Cost { get; init; }

        [JsonPropertyName("limit_usd")]
        public required decimal Limit { get; init; }

        [JsonPropertyName("remaining_usd")]
        public required decimal Remaining { get; init; }

        [JsonPropertyName("limit_reached")]
        public required bool IsLimitReached { get; init; }

        [JsonPropertyName("calls_without_cost")]
        public int CallsWithoutCost { get; init; }

        [JsonPropertyName("features")]
        public List<FeatureResponse>? Features { get; init; }
    }

    private sealed class FeatureResponse
    {
        [JsonPropertyName("feature")]
        public required string Feature { get; init; }

        [JsonPropertyName("calls")]
        public required int Calls { get; init; }

        [JsonPropertyName("cost_usd")]
        public required decimal Cost { get; init; }
    }
}
