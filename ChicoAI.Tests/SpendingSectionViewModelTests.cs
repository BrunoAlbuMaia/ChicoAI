using System.Globalization;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class SpendingSectionViewModelTests
{
    private static readonly AiSpending Month = new(
        new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Cost: 0.0037m, Limit: 1m, Remaining: 0.9963m)
    {
        Features = [new FeatureSpending("translation", 12, 0.0037m), new FeatureSpending("nova", 1, 0.00001m)]
    };

    private readonly SettingsManager _settingsManager = new(new FakeStorage());
    private readonly ControlledAiSpendingService _service = new();
    private readonly SpendingSectionViewModel _section;

    public SpendingSectionViewModelTests()
    {
        _settingsManager.Change(new AppSettings { AiKey = "chave" });
        _section = new SpendingSectionViewModel(_settingsManager, _service);
    }

    [Fact]
    public async Task Load_ShowsTheMonth()
    {
        Task load = _section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(("Buscando...", false), (_section.Message, _section.HasSpending));

        _service.Requests[0].Reply.SetResult(Month);
        await load;

        Assert.Equal("1 a 31 de dezembro, valor estimado", _section.Period);
        Assert.Equal("US$ 0,0037 de US$ 1,00", _section.Summary);
        Assert.Equal("US$ 0,9963", _section.Remaining);
        Assert.Equal("1,00", _section.Limit);
        Assert.Equal(0.37, _section.Percent, precision: 6);
        Assert.Equal(
            [
                KeyValuePair.Create("Tradução", "12 usos, US$ 0,0037"),
                KeyValuePair.Create("nova", "1 uso, menos de US$ 0,0001")
            ],
            _section.Features);
        Assert.Equal("", _section.Message);
    }

    [Fact]
    public async Task WithoutAKey_AsksForNothing_AndForgetsTheOldSpending()
    {
        await LoadAsync(Month);
        _settingsManager.Change(new AppSettings());

        await _section.LoadCommand.ExecuteAsync(null);

        Assert.Single(_service.Requests);
        Assert.False(_section.HasSpending);
        Assert.Contains("Conexão", _section.Message);
    }

    [Fact]
    public async Task AnotherKey_HidesTheOldSpending_WhileLoading()
    {
        await LoadAsync(Month);

        _ = _section.LoadCommand.ExecuteAsync(null);
        Assert.True(_section.HasSpending);

        _settingsManager.Change(new AppSettings { AiKey = "outra" });
        _ = _section.LoadCommand.ExecuteAsync(null);
        Assert.False(_section.HasSpending);
    }

    [Theory]
    [InlineData(true, false, false, false, "não respondeu")]
    [InlineData(false, true, false, false, "token")]
    [InlineData(false, false, true, false, "consultar")]
    [InlineData(false, false, false, true, "Atualize-a")]
    [InlineData(false, false, false, false, "esperado")]
    public async Task LoadFailure_ExplainsWhy(
        bool isOffline, bool isTokenRejected, bool isUnavailable, bool isNotFound, string expected)
    {
        Task load = _section.LoadCommand.ExecuteAsync(null);
        _service.Requests[0].Reply.SetException(new ChicoApiException(isOffline)
        {
            IsTokenRejected = isTokenRejected,
            IsUnavailable = isUnavailable,
            IsNotFound = isNotFound
        });
        await load;

        Assert.False(_section.HasSpending);
        Assert.Contains(expected, _section.Message);
    }

    [Theory]
    [InlineData(false, 0, "")]
    [InlineData(false, 1, "1 uso pode")]
    [InlineData(false, 3, "3 usos podem")]
    [InlineData(true, 3, "Limite atingido")]
    public async Task Message_SaysWhatMatters(bool isLimitReached, int callsWithoutCost, string expected)
    {
        await LoadAsync(Month with { IsLimitReached = isLimitReached, CallsWithoutCost = callsWithoutCost });

        Assert.StartsWith(expected, _section.Message);
        Assert.Equal(expected.Length == 0, _section.Message.Length == 0);
        Assert.Equal(isLimitReached, _section.Percent == 100);
    }

    [Theory]
    [InlineData("2,5", "2.5")]
    [InlineData(" 2.50 ", "2.5")]
    [InlineData("0,01", "0.01")]
    [InlineData("1000", "1000")]
    public async Task ValidLimit_IsSent_AndTheAnswerIsShown(string typed, string expected)
    {
        await LoadAsync(Month);

        _section.Limit = typed;

        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), _service.Requests[1].Limit);
        await AnswerLimitAsync(1, Month with { Limit = 7m });
        Assert.Equal(("7,00", null), (_section.Limit, _section.Warning));
        Assert.EndsWith("de US$ 7,00", _section.Summary);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1000,01")]
    [InlineData("1,005")]
    [InlineData("1.000")]
    [InlineData("1.000,00")]
    [InlineData("abc")]
    public async Task InvalidLimit_StaysInTheField_ButIsNotSent(string typed)
    {
        await LoadAsync(Month);

        _section.Limit = typed;

        Assert.Single(_service.Requests);
        Assert.Equal(typed, _section.Limit);
        Assert.Contains("0,01 a 1000", _section.Warning);

        _section.Limit = "1";
        Assert.Single(_service.Requests);
        Assert.Equal(("1,00", null), (_section.Limit, _section.Warning));
    }

    [Fact]
    public async Task LimitFailure_KeepsWhatWasTyped_AndLeavingAgainRetries()
    {
        await LoadAsync(Month);
        _section.Limit = "2";
        Task change = _section.ChangeLimitCommand.ExecutionTask!;
        _service.Requests[1].Reply.SetException(new ChicoApiException(isOffline: true));
        await change;

        Assert.Equal("2", _section.Limit);
        Assert.Contains("não respondeu", _section.Warning);
        Assert.Equal("US$ 0,0037 de US$ 1,00", _section.Summary);

        _section.Limit = "2";
        Assert.Equal(2m, _service.Requests[2].Limit);
    }

    [Fact]
    public async Task TwoQuickChanges_AreSentInOrder_AndTheLastOneStays()
    {
        await LoadAsync(Month);
        _section.Limit = "2";
        _section.Limit = "3";
        _section.Limit = "1";
        Task change = _section.ChangeLimitCommand.ExecutionTask!;
        Assert.Equal(2, _service.Requests.Count);

        _service.Requests[1].Reply.SetResult(Month with { Limit = 2m });
        await WaitForRequestsAsync(3);
        Assert.Equal("1", _section.Limit);
        Assert.Equal(1m, _service.Requests[2].Limit);

        _service.Requests[2].Reply.SetResult(Month);
        await change;
        Assert.Equal((3, "1,00"), (_service.Requests.Count, _section.Limit));
    }

    [Fact]
    public async Task LoadDuringAChange_WaitsForIt()
    {
        await LoadAsync(Month);
        _section.Limit = "2";

        Task load = _section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(2, _service.Requests.Count);

        _service.Requests[1].Reply.SetResult(Month with { Limit = 2m });
        await WaitForRequestsAsync(3);
        _service.Requests[2].Reply.SetResult(Month with { Limit = 2m });
        await load;

        Assert.Equal("2,00", _section.Limit);
    }

    [Fact]
    public async Task ChangeDuringALoad_DiscardsTheLoad()
    {
        await LoadAsync(Month);
        Task load = _section.LoadCommand.ExecuteAsync(null);

        _section.Limit = "2";
        await load;
        await AnswerLimitAsync(2, Month with { Limit = 2m });

        Assert.Equal("2,00", _section.Limit);
    }

    [Fact]
    public async Task KeyRemovedDuringAChange_DiscardsTheAnswer()
    {
        await LoadAsync(Month);
        _section.Limit = "2";
        _settingsManager.Change(new AppSettings());
        await _section.LoadCommand.ExecuteAsync(null);

        await AnswerLimitAsync(1, Month with { Limit = 2m });

        Assert.False(_section.HasSpending);
    }

    private async Task LoadAsync(AiSpending spending)
    {
        Task load = _section.LoadCommand.ExecuteAsync(null);
        _service.Requests[^1].Reply.SetResult(spending);
        await load;
    }

    private async Task AnswerLimitAsync(int index, AiSpending spending)
    {
        Task change = _section.ChangeLimitCommand.ExecutionTask!;
        _service.Requests[index].Reply.SetResult(spending);
        await change;
    }

    private async Task WaitForRequestsAsync(int count)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        while (_service.Requests.Count < count)
        {
            await Task.Delay(1, limit.Token);
        }
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
