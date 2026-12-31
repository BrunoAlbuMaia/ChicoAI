using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class AppNameMatcherTests
{
    private static readonly AppEntry[] Apps = [.. new[]
    {
        "7-Zip File Manager", "7-Zip Help", "Blend for Visual Studio", "Bloco de notas", "Calculadora", "Discord", "Excel", "Google Chrome",
        "Gerenciador do Serviços de Informações da Internet (IIS)", "Microsoft Edge", "Microsoft Teams", "Microsoft To Do",
        "Narrador", "Outlook (classic)", "Outlook", "Paint", "Spotify",
        "Visual Studio Code", "Visual Studio Insiders", "WhatsApp", "Word"
    }.Select(CreateApp)];

    // As frases erradas são as que o reconhecedor ouviu de verdade no teste com voz.
    [Theory]
    [InlineData("spotify", "Spotify")]
    [InlineData("spotfy", "Spotify")]
    [InlineData("zap", "WhatsApp")]
    [InlineData("tim", "Microsoft Teams")]
    [InlineData("tims", "Microsoft Teams")]
    [InlineData("times", "Microsoft Teams")]
    [InlineData("teams", "Microsoft Teams")]
    [InlineData("chrome", "Google Chrome")]
    [InlineData("edge", "Microsoft Edge")]
    [InlineData("visual studio code", "Visual Studio Code")]
    [InlineData("vs code", "Visual Studio Code")]
    [InlineData("ult look", "Outlook")]
    [InlineData("watclook", "Outlook")]
    [InlineData("watchlook", "Outlook")]
    [InlineData("outlook classic", "Outlook (classic)")]
    [InlineData("bloco de notas", "Bloco de notas")]
    public void Find_WhenCloseEnough_IsCertain(string spoken, string expected)
    {
        AppMatches matches = AppNameMatcher.Find(spoken, Apps, []);

        Assert.True(matches.IsCertain);
        Assert.Equal(expected, matches.Apps[0].Name);
    }

    [Theory]
    [InlineData("vinho atras")]
    [InlineData("geladeira")]
    [InlineData("porta")]
    [InlineData("navegador")]
    [InlineData("internet")]
    [InlineData("")]
    public void Find_WhenNothingIsClose_IsNotCertain(string spoken) =>
        Assert.False(AppNameMatcher.Find(spoken, Apps, []).IsCertain);

    [Fact]
    public void Find_WhenOnlyALittleSimilar_OffersInsteadOfOpening()
    {
        AppMatches matches = AppNameMatcher.Find("os patify", Apps, []);

        Assert.False(matches.IsCertain);
        Assert.Equal("Spotify", matches.Apps[0].Name);
    }

    [Fact]
    public void Find_WhenDifferentAppsTie_OffersThem()
    {
        AppMatches matches = AppNameMatcher.Find("visual studio", Apps, []);

        Assert.False(matches.IsCertain);
        Assert.Equal(
            ["Visual Studio Code", "Visual Studio Insiders", "Blend for Visual Studio"],
            matches.Apps.Select(app => app.Name));
    }

    [Fact]
    public void Find_WhenOneOfTheTiedIsFavorite_ChoosesIt()
    {
        AppMatches matches = AppNameMatcher.Find("visual studio", Apps, [CreateApp("Visual Studio Insiders")]);

        Assert.True(matches.IsCertain);
        Assert.Equal("Visual Studio Insiders", matches.Apps[0].Name);
    }

    [Fact]
    public void Find_WhenAFavoriteIsLessSimilar_ChoosesTheRightApp()
    {
        AppMatches matches = AppNameMatcher.Find("excel", Apps, [CreateApp("Word")]);

        Assert.True(matches.IsCertain);
        Assert.Equal("Excel", matches.Apps[0].Name);
    }

    [Fact]
    public void Find_WhenTheFavoriteIsNotInstalled_StillFindsIt()
    {
        AppMatches matches = AppNameMatcher.Find("meu jogo", Apps, [CreateApp("Meu Jogo")]);

        Assert.True(matches.IsCertain);
        Assert.Equal("Meu Jogo", matches.Apps[0].Name);
    }

    [Fact]
    public void Find_NeverRepeatsAFavoriteNorPassesTheLimit()
    {
        AppMatches matches = AppNameMatcher.Find("microsoft", Apps, [CreateApp("Microsoft Edge")]);

        Assert.InRange(matches.Apps.Count, 1, AppNameMatcher.MaxOptions);
        Assert.Equal(matches.Apps.Count, matches.Apps.Distinct().Count());
    }

    private static AppEntry CreateApp(string name) => new(name, $@"C:\Apps\{name}.exe");
}
