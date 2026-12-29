using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class ConnectionSectionViewModelTests
{
    private readonly SettingsManager _settingsManager = new(new FakeStorage());
    private readonly ControlledTranslatorService _service = new();
    private readonly ConnectionSectionViewModel _section;

    public ConnectionSectionViewModelTests()
    {
        _section = new ConnectionSectionViewModel(_settingsManager, _service);
    }

    [Theory]
    [InlineData("  https://api.exemplo.com/  ", "https://api.exemplo.com")]
    [InlineData("   ", AppSettings.DefaultApiAddress)]
    public void ValidAddress_IsCleanedAndSaved(string typed, string expected)
    {
        _section.ApiAddress = typed;

        Assert.Equal(expected, _settingsManager.Current.ApiAddress);
        Assert.Equal(expected, _section.ApiAddress);
        Assert.Null(_section.Warning);
    }

    [Fact]
    public async Task InvalidAddress_StaysInTheField_ButIsNotUsed()
    {
        _section.ApiAddress = "http://api.exemplo.com";

        Assert.Equal("http://api.exemplo.com", _section.ApiAddress);
        Assert.Equal(AppSettings.DefaultApiAddress, _settingsManager.Current.ApiAddress);
        Assert.Contains("https://", _section.Warning);

        await _section.TestCommand.ExecuteAsync(null);
        Assert.Empty(_service.Requests);

        _section.ApiAddress = "https://api.exemplo.com";

        Assert.Null(_section.Warning);
    }

    [Fact]
    public void Token_IsSaved_OnlyWhenItFitsInAHeader()
    {
        _section.ApiToken = " abc-123 ";
        Assert.Equal("abc-123", _settingsManager.Current.ApiToken);

        _section.ApiToken = "não serve";
        Assert.Equal("abc-123", _settingsManager.Current.ApiToken);
        Assert.Contains("token", _section.Warning);

        _section.ApiToken = "";
        Assert.Equal("", _settingsManager.Current.ApiToken);
        Assert.Null(_section.Warning);
    }

    [Fact]
    public void AiKey_IsSaved_OnlyWhenItFitsInAHeader()
    {
        _section.AiKey = " sk-123 ";
        Assert.Equal("sk-123", _settingsManager.Current.AiKey);

        foreach (string invalid in new[] { "não serve", new string('k', 301) })
        {
            _section.AiKey = invalid;
            Assert.Equal("sk-123", _settingsManager.Current.AiKey);
            Assert.Contains("chave", _section.Warning);
        }

        _section.AiKey = "";
        Assert.Equal("", _settingsManager.Current.AiKey);
        Assert.Null(_section.Warning);
    }

    [Fact]
    public void AiModel_InvalidStaysInTheField_AndEmptyGoesBackToTheDefault()
    {
        _section.AiModel = " outro-modelo ";
        Assert.Equal("outro-modelo", _settingsManager.Current.AiModel);

        _section.AiModel = "outro modelo";
        Assert.Equal("outro modelo", _section.AiModel);
        Assert.Equal("outro-modelo", _settingsManager.Current.AiModel);
        Assert.Contains("modelo", _section.Warning);

        _section.AiModel = "";
        Assert.Equal(AppSettings.DefaultAiModel, _settingsManager.Current.AiModel);
        Assert.Null(_section.Warning);
    }

    [Theory]
    [InlineData(false, null, "Conectado")]
    [InlineData(true, null, "Conectado, com IA")]
    [InlineData(false, AiProblem.KeyRefused, "Conectado, sem IA: chave recusada")]
    public async Task Test_ShowsConnected_AndIfTheAiWorked(bool byAi, AiProblem? problem, string expected)
    {
        Task test = _section.TestCommand.ExecuteAsync(null);
        Assert.Equal("Testando...", _section.Status);

        _service.Requests[0].Reply.SetResult(
            new Translation("Olá", Language.English, Language.Portuguese) { ByAi = byAi, AiProblem = problem });
        await test;

        Assert.Equal(expected, _section.Status);
    }

    [Theory]
    [InlineData(true, false, "Sem resposta")]
    [InlineData(false, true, "Token recusado")]
    [InlineData(false, false, "Não funcionou")]
    public async Task Test_ShowsWhyItFailed(bool isOffline, bool isTokenRejected, string expected)
    {
        Task test = _section.TestCommand.ExecuteAsync(null);
        _service.Requests[0].Reply.SetException(new TranslationException(isOffline) { IsTokenRejected = isTokenRejected });
        await test;

        Assert.Equal(expected, _section.Status);
    }

    [Fact]
    public async Task ChangeDuringTest_DiscardsTheResult()
    {
        Task test = _section.TestCommand.ExecuteAsync(null);

        _section.ApiToken = "outro";
        await test;

        Assert.Equal("", _section.Status);
    }

    [Fact]
    public async Task SecondTest_ReplacesTheFirst()
    {
        Task first = _section.TestCommand.ExecuteAsync(null);
        Task second = _section.TestCommand.ExecuteAsync(null);
        await first;
        Assert.Equal("Testando...", _section.Status);

        _service.Requests[1].Reply.SetResult(new Translation("Olá", Language.English, Language.Portuguese));
        await second;

        Assert.Equal("Conectado", _section.Status);
    }

    private sealed class FakeStorage : ISettingsStorage
    {
        public AppSettings Load() => new();

        public bool Save(AppSettings settings) => true;
    }
}
