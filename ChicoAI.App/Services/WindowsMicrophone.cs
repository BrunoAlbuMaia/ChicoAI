using System.Runtime.InteropServices;

namespace ChicoAI.App.Services;

/// <summary>Grava pelo microfone padrão do Windows, que já converte o som para o formato pedido.</summary>
/// <remarks>O som só passa pela memória: nada é gravado em disco.</remarks>
public sealed class WindowsMicrophone : IMicrophone
{
    private const int SampleRate = 16_000;
    private const int ChunkSamples = SampleRate / 10;
    private const int ChunkBytes = ChunkSamples * sizeof(short);

    // Enquanto um pedaço é lido, o Windows grava nos outros.
    private const int ChunkCount = 4;

    // Um fone Bluetooth pode levar um ou dois segundos para começar.
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(4);

    // Valores definidos pelo Windows.
    private const uint DefaultDevice = uint.MaxValue;
    private const uint NotifyByEvent = 0x50000;
    private const ushort PcmFormat = 1;
    private const uint ChunkIsReady = 1;

    private static readonly uint HeaderSize = (uint)Marshal.SizeOf<ChunkHeader>();

    // Uma thread própria, porque ela passa quase todo o tempo esperando o próximo pedaço.
    public Task RecordAsync(Action<float[]> onSound, CancellationToken stop) =>
        Task.Factory.StartNew(
            () => Record(onSound, stop), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private static void Record(Action<float[]> onSound, CancellationToken stop)
    {
        using var ready = new AutoResetEvent(false);
        var format = new SoundFormat
        {
            Tag = PcmFormat,
            Channels = 1,
            SamplesPerSecond = SampleRate,
            BytesPerSecond = SampleRate * sizeof(short),
            BlockAlign = sizeof(short),
            BitsPerSample = 8 * sizeof(short)
        };

        Check(waveInOpen(
            out nint device, DefaultDevice, ref format, ready.SafeWaitHandle.DangerousGetHandle(), 0, NotifyByEvent));

        // Cada bloco tem o cabeçalho e, logo depois, o espaço do som.
        int blockSize = (int)HeaderSize + ChunkBytes;
        nint memory = Marshal.AllocHGlobal(blockSize * ChunkCount);
        nint[] headers = [.. Enumerable.Range(0, ChunkCount).Select(index => memory + (index * blockSize))];
        int prepared = 0;

        try
        {
            foreach (nint header in headers)
            {
                var content = new ChunkHeader { Data = header + (nint)HeaderSize, Length = ChunkBytes };
                Marshal.StructureToPtr(content, header, false);
                Check(waveInPrepareHeader(device, header, HeaderSize));
                prepared++;
                Check(waveInAddBuffer(device, header, HeaderSize));
            }

            Check(waveInStart(device));
            ReadChunks(device, headers, ready, onSound, stop);
        }
        finally
        {
            // O Windows precisa devolver os blocos antes de a memória ser liberada.
            waveInReset(device);

            foreach (nint header in headers.Take(prepared))
            {
                waveInUnprepareHeader(device, header, HeaderSize);
            }

            waveInClose(device);
            Marshal.FreeHGlobal(memory);
        }
    }

    private static void ReadChunks(
        nint device, nint[] headers, AutoResetEvent ready, Action<float[]> onSound, CancellationToken stop)
    {
        WaitHandle[] signals = [ready, stop.WaitHandle];
        int next = 0;

        while (!stop.IsCancellationRequested)
        {
            if (WaitHandle.WaitAny(signals, LongestWait) == WaitHandle.WaitTimeout)
            {
                throw new VoiceException(isMicrophone: true, "O microfone parou de entregar som.");
            }

            // Um aviso pode valer por mais de um pedaço.
            while (!stop.IsCancellationRequested)
            {
                ChunkHeader header = Marshal.PtrToStructure<ChunkHeader>(headers[next]);

                if ((header.Flags & ChunkIsReady) == 0)
                {
                    break;
                }

                onSound(ReadSamples(header));
                Check(waveInAddBuffer(device, headers[next], HeaderSize));
                next = (next + 1) % headers.Length;
            }
        }
    }

    private static float[] ReadSamples(ChunkHeader header)
    {
        var samples = new short[header.Recorded / sizeof(short)];
        Marshal.Copy(header.Data, samples, 0, samples.Length);
        return Array.ConvertAll(samples, sample => sample / 32768f);
    }

    private static void Check(uint error)
    {
        if (error != 0)
        {
            throw new VoiceException(isMicrophone: true, $"O Windows não abriu o microfone. Erro {error}.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SoundFormat
    {
        public ushort Tag;
        public ushort Channels;
        public uint SamplesPerSecond;
        public uint BytesPerSecond;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ChunkHeader
    {
        public nint Data;
        public uint Length;
        public uint Recorded;
        public nint User;
        public uint Flags;
        public uint Loops;
        public nint Next;
        public nint Reserved;
    }

    [DllImport("winmm.dll")]
    private static extern uint waveInOpen(
        out nint device, uint deviceId, ref SoundFormat format, nint callback, nint instance, uint flags);

    [DllImport("winmm.dll")]
    private static extern uint waveInPrepareHeader(nint device, nint header, uint size);

    [DllImport("winmm.dll")]
    private static extern uint waveInAddBuffer(nint device, nint header, uint size);

    [DllImport("winmm.dll")]
    private static extern uint waveInStart(nint device);

    [DllImport("winmm.dll")]
    private static extern uint waveInReset(nint device);

    [DllImport("winmm.dll")]
    private static extern uint waveInUnprepareHeader(nint device, nint header, uint size);

    [DllImport("winmm.dll")]
    private static extern uint waveInClose(nint device);
}
