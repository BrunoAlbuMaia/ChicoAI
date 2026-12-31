using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace ChicoAI.App.Services;

/// <summary>Reconhece português com o TinyASR, sem internet.</summary>
/// <remarks>O modelo ocupa cerca de 50 MB. Ele entra na memória ao ouvir e sai depois de um tempo sem uso.</remarks>
public sealed class TinyAsrRecognizer : ISpeechRecognizer, IDisposable
{
    /// <summary>Quanto o modelo espera pela próxima frase antes de sair da memória.</summary>
    public static readonly TimeSpan IdleTime = TimeSpan.FromMinutes(1);

    private const string Language = "pt";
    private const uint Threads = 2;
    private const uint DefaultBeam = 0;
    private const int ErrorLength = 512;

    private readonly string _modelFile;
    private readonly string _voiceDetectorFile;
    private readonly ITimer _unloadTimer;

    // Uma frase por vez, e o modelo nunca sai da memória no meio de uma.
    private readonly SemaphoreSlim _inUse = new(1, 1);

    private nint _model;

    /// <param name="folder">A pasta com o modelo e o detector de fala.</param>
    /// <param name="time">O relógio que conta o tempo sem uso.</param>
    public TinyAsrRecognizer(string folder, TimeProvider time)
    {
        _modelFile = Path.Combine(folder, "en-es-it-pt.tzf");
        _voiceDetectorFile = Path.Combine(folder, "silero_vad.onnx");
        _unloadTimer = time.CreateTimer(
            _ => UnloadIfIdle(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Verdadeiro com o modelo na memória.</summary>
    public bool IsLoaded => _model != 0;

    public async Task<string> RecognizeAsync(IAsyncEnumerable<float[]> sound, CancellationToken cancellation)
    {
        await _inUse.WaitAsync(cancellation);

        try
        {
            _unloadTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

            // Fora da thread da tela: carregar e reconhecer ocupam o processador.
            return await Task.Run(() => ListenToPhraseAsync(sound, cancellation), cancellation);
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            throw new VoiceException(isMicrophone: false, "A biblioteca de voz não abriu.", error);
        }
        finally
        {
            _unloadTimer.Change(IdleTime, Timeout.InfiniteTimeSpan);
            _inUse.Release();
        }
    }

    public void Dispose()
    {
        _unloadTimer.Dispose();
        UnloadIfIdle();
    }

    private async Task<string> ListenToPhraseAsync(IAsyncEnumerable<float[]> sound, CancellationToken cancellation)
    {
        Load();
        var error = new byte[ErrorLength];
        nint session = TinyAsrNative.tinyasr_session_new(_model, Language, 0, DefaultBeam, 0, error, ErrorLength);

        if (session == 0)
        {
            throw CreateException(error);
        }

        try
        {
            await foreach (float[] chunk in sound.WithCancellation(cancellation))
            {
                string phrase = ReadPhrase(TinyAsrNative.tinyasr_session_push(session, chunk, (nuint)chunk.Length));

                if (phrase.Length > 0)
                {
                    return phrase;
                }
            }

            return ReadPhrase(TinyAsrNative.tinyasr_session_finish(session));
        }
        finally
        {
            TinyAsrNative.tinyasr_session_free(session);
        }
    }

    private void Load()
    {
        if (IsLoaded)
        {
            return;
        }

        var error = new byte[ErrorLength];
        _model = TinyAsrNative.tinyasr_load_file(_modelFile, _voiceDetectorFile, error, ErrorLength);

        if (!IsLoaded)
        {
            throw CreateException(error);
        }

        TinyAsrNative.tinyasr_set_threads(_model, Threads);
    }

    private void UnloadIfIdle()
    {
        // Em uso, quem está ouvindo recomeça a espera ao terminar.
        if (!_inUse.Wait(0))
        {
            return;
        }

        try
        {
            if (IsLoaded)
            {
                TinyAsrNative.tinyasr_free(_model);
                _model = 0;
            }
        }
        finally
        {
            _inUse.Release();
        }
    }

    /// <summary>Junta as palavras definitivas. Os outros avisos, como as provisórias e as pausas, não terminam a frase.</summary>
    private static string ReadPhrase(nint json)
    {
        if (Marshal.PtrToStringUTF8(json) is not { Length: > 0 } text)
        {
            return "";
        }

        using JsonDocument events = JsonDocument.Parse(text);
        return string.Join(' ', events.RootElement.EnumerateArray()
            .Where(item => item.GetProperty("type").ValueEquals("commit"))
            .SelectMany(item => item.GetProperty("words").EnumerateArray())
            .Select(word => word.GetProperty("text").GetString()));
    }

    private static VoiceException CreateException(byte[] error) =>
        new(isMicrophone: false, $"O modelo de voz não abriu: {Encoding.UTF8.GetString(error).TrimEnd('\0')}");
}
