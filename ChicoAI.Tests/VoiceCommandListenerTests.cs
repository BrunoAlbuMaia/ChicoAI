using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class VoiceCommandListenerTests
{
    private readonly FakeVoice _voice = new();
    private readonly FakeApps _apps = new();
    private readonly ManualTimeProvider _time = new();
    private readonly VoiceCommandListener _listener;

    public VoiceCommandListenerTests()
    {
        _apps.Installed.SetResult([FakeApps.App("Spotify"), FakeApps.App("Google Chrome")]);
        _listener = new VoiceCommandListener(_voice, _voice, _apps, _apps, _time);
    }

    [Fact]
    public async Task ListenAsync_WhenAskedForAnApp_FindsItWithoutOpening()
    {
        _voice.Phrase = "Chico, abre o Spotify.";

        VoiceResult result = await _listener.ListenAsync(CancellationToken.None);

        Assert.Equal(VoiceOutcome.Certain, result.Outcome);
        Assert.Equal("Spotify", result.Apps[0].Name);
        Assert.Equal("Chico, abre o Spotify.", result.Heard);
        Assert.Empty(_apps.Opened);
    }

    [Theory]
    [InlineData("Que horas são agora?", VoiceOutcome.NotARequest)]
    [InlineData("Abre a geladeira", VoiceOutcome.Unsure)]
    [InlineData("", VoiceOutcome.NothingHeard)]
    public async Task ListenAsync_WhenThereIsNoCertainApp_SaysWhy(string phrase, VoiceOutcome expected)
    {
        _voice.Phrase = phrase;

        VoiceResult result = await _listener.ListenAsync(CancellationToken.None);

        Assert.Equal(expected, result.Outcome);
        Assert.Equal(phrase, result.Heard);
    }

    [Fact]
    public async Task ListenAsync_ClosesTheMicrophoneBeforeSayingItStopped()
    {
        _voice.Phrase = "Abre o Spotify";
        bool? wasOpen = null;
        _listener.StoppedListening += (_, _) => wasOpen = _voice.IsMicrophoneOpen;

        await _listener.ListenAsync(CancellationToken.None);

        Assert.False(wasOpen);
    }

    [Fact]
    public async Task ListenAsync_WhenNobodySpeaks_StopsAtTheLimit()
    {
        Task<VoiceResult> listening = _listener.ListenAsync(CancellationToken.None);
        Assert.True(_voice.IsMicrophoneOpen);

        _time.Advance(VoiceCommandListener.LongestPhrase);
        VoiceResult result = await listening;

        Assert.Equal(VoiceOutcome.NothingHeard, result.Outcome);
        Assert.False(_voice.IsMicrophoneOpen);
    }

    [Fact]
    public async Task ListenAsync_WhenTheMicrophoneGivesPerfectSilence_SaysItIsTheMicrophone()
    {
        _voice.Sound = [new float[10]];
        Task<VoiceResult> listening = _listener.ListenAsync(CancellationToken.None);

        _time.Advance(VoiceCommandListener.LongestPhrase);

        Assert.Equal(VoiceOutcome.NoMicrophone, (await listening).Outcome);
    }

    [Fact]
    public async Task ListenAsync_WhenCanceled_ClosesTheMicrophone()
    {
        using var cancellation = new CancellationTokenSource();
        Task<VoiceResult> listening = _listener.ListenAsync(cancellation.Token);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listening);
        Assert.False(_voice.IsMicrophoneOpen);
    }

    [Fact]
    public async Task ListenAsync_WhenTheMicrophoneFails_SaysSo()
    {
        _voice.MicrophoneError = new VoiceException(isMicrophone: true, "Teste");

        Assert.Equal(VoiceOutcome.NoMicrophone, (await _listener.ListenAsync(CancellationToken.None)).Outcome);
    }

    [Fact]
    public async Task ListenAsync_WhenTheRecognizerFails_SaysSoAndClosesTheMicrophone()
    {
        _voice.RecognizerError = new VoiceException(isMicrophone: false, "Teste");

        Assert.Equal(VoiceOutcome.Unavailable, (await _listener.ListenAsync(CancellationToken.None)).Outcome);
        Assert.False(_voice.IsMicrophoneOpen);
    }
}
