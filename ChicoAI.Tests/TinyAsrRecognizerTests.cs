using System.IO;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Com a biblioteca e o modelo de verdade, os mesmos que vão no instalador.</summary>
/// <remarks>Rodam sozinhos: o modelo ocupa o processador e atrasaria os testes que dependem do relógio.</remarks>
[Collection(nameof(TinyAsrRecognizerTests))]
[CollectionDefinition(nameof(TinyAsrRecognizerTests), DisableParallelization = true)]
public sealed class TinyAsrRecognizerTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Voz");

    private readonly ManualTimeProvider _time = new();

    [Fact]
    public async Task RecognizeAsync_WhenNobodySpeaks_ReturnsNothing()
    {
        using var recognizer = new TinyAsrRecognizer(Folder, _time);

        Assert.Equal("", await recognizer.RecognizeAsync(Silence(), CancellationToken.None));
    }

    [Fact]
    public async Task TheModel_LeavesTheMemoryOnlyAfterTheIdleTime()
    {
        using var recognizer = new TinyAsrRecognizer(Folder, _time);
        Assert.False(recognizer.IsLoaded);

        await recognizer.RecognizeAsync(Silence(), CancellationToken.None);
        _time.Advance(TinyAsrRecognizer.IdleTime / 2);
        Assert.True(recognizer.IsLoaded);

        // Uma frase nova recomeça a espera.
        await recognizer.RecognizeAsync(Silence(), CancellationToken.None);
        _time.Advance(TinyAsrRecognizer.IdleTime / 2);
        Assert.True(recognizer.IsLoaded);

        _time.Advance(TinyAsrRecognizer.IdleTime / 2);
        Assert.False(recognizer.IsLoaded);

        Assert.Equal("", await recognizer.RecognizeAsync(Silence(), CancellationToken.None));
    }

    [Fact]
    public async Task RecognizeAsync_WhenTheModelIsMissing_SaysItIsNotTheMicrophone()
    {
        using var recognizer = new TinyAsrRecognizer(Path.Combine(Folder, "nada"), _time);

        var error = await Assert.ThrowsAsync<VoiceException>(
            () => recognizer.RecognizeAsync(Silence(), CancellationToken.None));

        Assert.False(error.IsMicrophone);
    }

    private static async IAsyncEnumerable<float[]> Silence()
    {
        for (int chunk = 0; chunk < 10; chunk++)
        {
            await Task.Yield();
            yield return new float[1600];
        }
    }
}
