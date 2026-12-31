using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Um microfone e um reconhecedor de mentira.</summary>
internal sealed class FakeVoice : IMicrophone, ISpeechRecognizer
{
    /// <summary>O som que o microfone entrega ao abrir.</summary>
    public float[][] Sound { get; set; } = [[0.1f, -0.1f]];

    /// <summary>A frase entendida depois do primeiro pedaço de som. Nula para esperar o som acabar.</summary>
    public string? Phrase { get; set; }

    public VoiceException? MicrophoneError { get; set; }

    public VoiceException? RecognizerError { get; set; }

    public bool IsMicrophoneOpen { get; private set; }

    public async Task RecordAsync(Action<float[]> onSound, CancellationToken stop)
    {
        if (MicrophoneError is not null)
        {
            throw MicrophoneError;
        }

        IsMicrophoneOpen = true;
        Array.ForEach(Sound, onSound);
        await Task.Delay(Timeout.Infinite, stop).ContinueWith(_ => { }, TaskScheduler.Default);
        IsMicrophoneOpen = false;
    }

    public async Task<string> RecognizeAsync(IAsyncEnumerable<float[]> sound, CancellationToken cancellation)
    {
        if (RecognizerError is not null)
        {
            throw RecognizerError;
        }

        await foreach (float[] _ in sound.WithCancellation(cancellation))
        {
            if (Phrase is not null)
            {
                return Phrase;
            }
        }

        return "";
    }
}
