using System.Net;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Testa o pedido e a resposta sem precisar da ChicoAPI ligada.</summary>
public sealed class AiSpendingApiServiceTests
{
    private const string Reply = """
        {
          "since": "2026-12-01T00:00:00-03:00", "until": "2027-01-01T00:00:00-03:00",
          "calls": 2, "cost_usd": 1.1e-05, "calls_without_cost": 1,
          "limit_usd": 1.0, "remaining_usd": 0.999989, "limit_reached": false,
          "features": [{ "feature": "translation", "calls": 2, "cost_usd": 1.1e-05, "calls_without_cost": 1,
                         "quantities": { "output_tokens": 3.0 } }]
        }
        """;

    private readonly SettingsManager _settingsManager = new(new FakeStorage());

    [Fact]
    public async Task Get_FollowsTheContract()
    {
        var handler = new FakeHandler(_ => FakeHandler.Json(HttpStatusCode.OK, Reply));

        AiSpending spending = await Create(handler).GetCurrentMonthAsync(CancellationToken.None);

        Assert.Equal("GET http://127.0.0.1:8000/v1/usage", handler.Target);
        Assert.Equal(("Bearer token", "chave", null), (handler.Authorization, handler.AiKey, handler.Body));
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), (spending.FirstDay, spending.LastDay));
        Assert.Equal((0.000011m, 1m, 0.999989m), (spending.Cost, spending.Limit, spending.Remaining));
        Assert.Equal((false, 1), (spending.IsLimitReached, spending.CallsWithoutCost));
        Assert.Equal([new FeatureSpending("translation", 2, 0.000011m)], spending.Features);
    }

    [Fact]
    public async Task ChangeLimit_FollowsTheContract()
    {
        var handler = new FakeHandler(_ => FakeHandler.Json(HttpStatusCode.OK, Reply));

        await Create(handler).ChangeLimitAsync(2.50m, CancellationToken.None);

        Assert.Equal("PUT http://127.0.0.1:8000/v1/usage/limit", handler.Target);
        Assert.Equal("""{"limit_usd":2.50}""", handler.Body);
        Assert.Equal("chave", handler.AiKey);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, true, false, false)]
    [InlineData(HttpStatusCode.ServiceUnavailable, false, true, false)]
    [InlineData(HttpStatusCode.NotFound, false, false, true)]
    [InlineData(HttpStatusCode.UnprocessableEntity, false, false, false)]
    public async Task Failure_SaysWhy(HttpStatusCode status, bool isTokenRejected, bool isUnavailable, bool isNotFound)
    {
        AiSpendingApiService service = Create(new FakeHandler(_ => FakeHandler.Json(status, "{}")));

        var error = await Assert.ThrowsAsync<ChicoApiException>(
            () => service.GetCurrentMonthAsync(CancellationToken.None));

        Assert.Equal(
            (isTokenRejected, isUnavailable, isNotFound, false),
            (error.IsTokenRejected, error.IsUnavailable, error.IsNotFound, error.IsOffline));
    }

    [Fact]
    public async Task OldApiWithoutTheLimit_IsAFailure_InsteadOfZero()
    {
        AiSpendingApiService service = Create(new FakeHandler(_ => FakeHandler.Json(
            HttpStatusCode.OK,
            """{"since":"2026-12-01T00:00:00Z","until":"2027-01-01T00:00:00Z","calls":0,"cost_usd":0,"features":[]}""")));

        await Assert.ThrowsAsync<ChicoApiException>(() => service.GetCurrentMonthAsync(CancellationToken.None));
    }

    private AiSpendingApiService Create(FakeHandler handler)
    {
        _settingsManager.Change(new AppSettings { ApiToken = "token", AiKey = "chave" });
        return new AiSpendingApiService(new ChicoApiClient(handler, _settingsManager));
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
