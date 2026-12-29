using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

public sealed class TranslatorViewModelTests
{
    private static readonly TimeSpan AlmostPause = TimeSpan.FromMilliseconds(499);
    private static readonly TimeSpan OneMillisecond = TimeSpan.FromMilliseconds(1);
    private static readonly Translation Hello = new("Hello", Language.Portuguese, Language.English);

    private readonly ControlledTranslatorService _service = new();
    private readonly FakeClipboard _clipboard = new();
    private readonly ManualTimeProvider _time = new();
    private readonly TranslatorViewModel _translator;

    public TranslatorViewModelTests() => _translator = new TranslatorViewModel(_service, _clipboard, _time);

    [Fact]
    public async Task Typing_TranslatesOnlyAfterThePause()
    {
        _translator.Draft = "Ol";
        _time.Advance(AlmostPause);
        _translator.Draft = "Olá";
        Task translating = _translator.TranslateAfterPauseCommand.ExecutionTask!;
        _time.Advance(AlmostPause);

        Assert.Empty(_service.Requests);

        _time.Advance(OneMillisecond);
        Assert.True(SpinWait.SpinUntil(() => _service.Requests.Count == 1, TimeSpan.FromSeconds(5)));
        Assert.Equal(("Olá", Language.Portuguese), (_service.Requests[0].Text, _service.Requests[0].Source));

        _service.Requests[0].Reply.SetResult(Hello);
        await translating;

        Assert.Equal(Hello, _translator.Translation);
        Assert.Equal("Olá", _translator.Draft);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public async Task ClearingTheField_RemovesTranslationAndDisablesCopy(string blank)
    {
        await TranslateAsync("Olá", Hello);
        Assert.True(_translator.CopyCommand.CanExecute(null));

        _translator.Draft = blank;
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Null(_translator.Translation);
        Assert.False(_translator.CopyCommand.CanExecute(null));
        Assert.Single(_service.Requests);
    }

    [Fact]
    public async Task NewRequest_CancelsPreviousOne()
    {
        _translator.Draft = "Primeiro";
        Task first = _translator.TranslateCommand.ExecuteAsync(null);
        _translator.Draft = "Segundo";
        Task second = _translator.TranslateCommand.ExecuteAsync(null);

        await first;
        Assert.Null(_translator.Translation);
        Assert.Equal("Traduzindo...", _translator.Status);

        _service.Requests[1].Reply.SetResult(Hello);
        await second;

        Assert.Equal(Hello, _translator.Translation);
        Assert.Equal("", _translator.Status);
    }

    [Theory]
    [InlineData(true, false, "não respondeu")]
    [InlineData(false, true, "recusou o token")]
    [InlineData(false, false, "Não consegui traduzir")]
    public async Task Failure_ShowsWarningKeepsDraft_AndRetryClearsIt(bool isOffline, bool isTokenRejected, string expected)
    {
        _translator.Draft = "Olá";
        Task failing = _translator.TranslateCommand.ExecuteAsync(null);
        _service.Requests[0].Reply.SetException(new TranslationException(isOffline) { IsTokenRejected = isTokenRejected });
        await failing;

        Assert.Contains(expected, _translator.Error);
        Assert.Null(_translator.Translation);
        Assert.Equal(("Olá", ""), (_translator.Draft, _translator.Status));

        await TranslateAsync("Olá", Hello);

        Assert.Null(_translator.Error);
        Assert.Equal(Hello, _translator.Translation);
    }

    [Fact]
    public async Task AiFailure_ShowsTheTranslation_AndANotice()
    {
        await TranslateAsync("Olá", Hello with { AiProblem = AiProblem.NoCredit });

        Assert.Equal("Hello", _translator.Translation?.Text);
        Assert.Null(_translator.Error);
        Assert.Equal("Sem IA: conta sem crédito", _translator.Status);

        await TranslateAsync("Oi", Hello);

        Assert.Equal("", _translator.Status);
    }

    [Fact]
    public async Task Swap_ExchangesLanguages_AndTranslationBecomesTheDraft()
    {
        await TranslateAsync("Olá", Hello);

        _translator.SwapCommand.Execute(null);

        Assert.Equal(("Inglês", "Português"), (_translator.SourceName, _translator.TargetName));
        Assert.Equal("Hello", _translator.Draft);
        Assert.Equal(("Hello", Language.English), (_service.Requests[^1].Text, _service.Requests[^1].Source));
    }

    [Fact]
    public async Task Swap_WhileWaiting_KeepsWhatWasTyped()
    {
        await TranslateAsync("Olá", Hello);
        _translator.Draft = "Good morning";

        _translator.SwapCommand.Execute(null);

        Assert.Equal("Good morning", _translator.Draft);
        Assert.Equal(("Good morning", Language.English), (_service.Requests[^1].Text, _service.Requests[^1].Source));
    }

    [Fact]
    public void Swap_WhenEmpty_OnlyExchangesLanguages()
    {
        _translator.SwapCommand.Execute(null);

        Assert.Equal(Language.English, _translator.Source);
        Assert.Empty(_service.Requests);
    }

    [Fact]
    public async Task Copy_WarnsOnlyWhenItWorked()
    {
        int copies = 0;
        _translator.Copied += (_, _) => copies++;
        await TranslateAsync("Olá", Hello);

        _clipboard.IsBusy = true;
        _translator.CopyCommand.Execute(null);
        Assert.Equal(("Não consegui copiar", 0), (_translator.Status, copies));

        _clipboard.IsBusy = false;
        _translator.CopyCommand.Execute(null);
        Assert.Equal(("", 1), (_translator.Status, copies));
        Assert.Equal("Hello", _clipboard.Text);
    }

    private async Task TranslateAsync(string text, Translation reply)
    {
        _translator.Draft = text;
        Task translating = _translator.TranslateCommand.ExecuteAsync(null);
        _service.Requests[^1].Reply.SetResult(reply);
        await translating;
    }
}
