using System.Threading.Channels;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Liga o microfone ao reconhecedor e procura o app pedido entre os instalados.</summary>
public sealed class VoiceCommandListener(
    IMicrophone microphone,
    ISpeechRecognizer recognizer,
    IAppCatalog catalog,
    IFavoritesStorage favorites,
    TimeProvider time) : IVoiceCommandListener
{
    /// <summary>O microfone nunca fica aberto mais que isso.</summary>
    public static readonly TimeSpan LongestPhrase = TimeSpan.FromSeconds(10);

    public event EventHandler? StoppedListening;

    public async Task<VoiceResult> ListenAsync(CancellationToken cancellation)
    {
        // Ler a lista leva mais de um segundo. Começa já, enquanto a pessoa fala.
        Task<IReadOnlyList<AppEntry>> installed = catalog.ListAsync();
        string phrase;
        bool hadSound;

        try
        {
            (phrase, hadSound) = await HearPhraseAsync(cancellation);
        }
        catch (VoiceException error)
        {
            return new VoiceResult(error.IsMicrophone ? VoiceOutcome.NoMicrophone : VoiceOutcome.Unavailable, "", []);
        }

        StoppedListening?.Invoke(this, EventArgs.Empty);

        if (phrase.Length == 0)
        {
            // Um microfone de verdade sempre capta algum ruído. Silêncio perfeito é bloqueio ou botão de mudo.
            return new VoiceResult(hadSound ? VoiceOutcome.NothingHeard : VoiceOutcome.NoMicrophone, "", []);
        }

        if (OpenAppPhrase.FindAppName(phrase) is not { } name)
        {
            return new VoiceResult(VoiceOutcome.NotARequest, phrase, []);
        }

        AppMatches matches = AppNameMatcher.Find(name, await installed.WaitAsync(cancellation), favorites.Load());
        return new VoiceResult(matches.IsCertain ? VoiceOutcome.Certain : VoiceOutcome.Unsure, phrase, matches.Apps);
    }

    private async Task<(string Phrase, bool HadSound)> HearPhraseAsync(CancellationToken cancellation)
    {
        using var limit = new CancellationTokenSource(LongestPhrase, time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation, limit.Token);

        // Guarda o som enquanto o modelo carrega, para não perder o começo da frase.
        var sound = Channel.CreateUnbounded<float[]>();
        bool hadSound = false;
        Task recording = RecordAsync();

        try
        {
            string phrase = await recognizer.RecognizeAsync(sound.Reader.ReadAllAsync(cancellation), cancellation);
            return (phrase, hadSound);
        }
        finally
        {
            // Com frase, erro ou cancelamento, só sai daqui com o microfone fechado.
            await stop.CancelAsync();
            await recording;
        }

        async Task RecordAsync()
        {
            try
            {
                await microphone.RecordAsync(
                    chunk =>
                    {
                        hadSound |= chunk.AsSpan().ContainsAnyExcept(0f);
                        sound.Writer.TryWrite(chunk);
                    },
                    stop.Token);
                sound.Writer.Complete();
            }
            catch (VoiceException error)
            {
                // Quem está lendo o som recebe o erro.
                sound.Writer.Complete(error);
            }
        }
    }
}
