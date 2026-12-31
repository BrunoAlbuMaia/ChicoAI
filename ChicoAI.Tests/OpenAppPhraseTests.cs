using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class OpenAppPhraseTests
{
    [Theory]
    [InlineData("Chico, abre o Spotify.", "spotify")]
    [InlineData("Abre o WhatsApp...", "whatsapp")]
    [InlineData("Abro Visual Studio Code.", "visual studio code")]
    [InlineData("Abrir o Google Chrome.", "google chrome")]
    [InlineData("Chico, abra a calculadora", "calculadora")]
    [InlineData("Oi, Chico, pode abrir o Excel, por favor?", "excel")]
    [InlineData("Abre aí o Word pra mim", "word")]
    [InlineData("ABRE O BLOCO DE NOTAS", "bloco de notas")]
    [InlineData("Abre a Música", "musica")]
    public void FindAppName_WhenAskedToOpen_ReturnsTheName(string phrase, string expected) =>
        Assert.Equal(expected, OpenAppPhrase.FindAppName(phrase));

    [Theory]
    [InlineData("")]
    [InlineData("...")]
    [InlineData("Chico")]
    [InlineData("Que horas são agora?")]
    [InlineData("Fala o que quiser...")]
    [InlineData("Não abre o Spotify")]
    [InlineData("O Spotify abre sozinho")]
    [InlineData("Fecha o Spotify")]
    [InlineData("Abre")]
    [InlineData("Abre o")]
    [InlineData("Abre aí, por favor")]
    public void FindAppName_WhenNotAskedToOpen_ReturnsNull(string phrase) =>
        Assert.Null(OpenAppPhrase.FindAppName(phrase));
}
