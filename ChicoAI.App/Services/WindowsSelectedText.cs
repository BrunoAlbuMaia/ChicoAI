using System.Diagnostics;
using System.Runtime.InteropServices;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Lê e troca o texto selecionado copiando e colando no lugar da pessoa.</summary>
/// <remarks>Precisa ser chamado na thread da tela, a única que pode usar a área de transferência no WPF.</remarks>
public sealed class WindowsSelectedText : ISelectedText
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan LongestKeyPress = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan LongestCopy = TimeSpan.FromSeconds(1);

    // Alguns programas gravam o que copiaram em mais de uma etapa.
    private static readonly TimeSpan CopySettling = TimeSpan.FromMilliseconds(40);

    // O programa só lê a área de transferência um pouco depois da tecla. Devolver antes colaria o conteúdo antigo.
    private static readonly TimeSpan PasteSettling = TimeSpan.FromMilliseconds(400);

    public async Task<TextSelection?> ReadAsync(CancellationToken cancellationToken)
    {
        nint window = GetForegroundWindow();
        SimulatedKeys.KeepMenuClosed();

        // Com o Alt do atalho ainda apertado, o programa receberia Ctrl+Alt+C.
        if (!await WaitAsync(() => !SimulatedKeys.IsAltDown, LongestKeyPress, cancellationToken))
        {
            return null;
        }

        try
        {
            ClipboardBackup backup = await ClipboardBackup.TakeAsync();

            try
            {
                string text = await CopyAsync(cancellationToken);
                return text.Length > 0 && GetForegroundWindow() == window ? new TextSelection(text, window) : null;
            }
            finally
            {
                await backup.RestoreAsync();
            }
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    public async Task<bool> ReplaceAsync(TextSelection selection, string text, CancellationToken cancellationToken)
    {
        if (SimulatedKeys.IsAltDown || GetForegroundWindow() != selection.Window)
        {
            return false;
        }

        try
        {
            ClipboardBackup backup = await ClipboardBackup.TakeAsync();

            try
            {
                // Copiar de novo mostra se a pessoa continuou escrevendo ou já enviou a mensagem.
                if (await CopyAsync(cancellationToken) != selection.Text)
                {
                    return false;
                }

                await ClipboardBackup.PutTextAsync(text.ReplaceLineEndings("\r\n"));
                cancellationToken.ThrowIfCancellationRequested();

                if (GetForegroundWindow() != selection.Window)
                {
                    return false;
                }

                SimulatedKeys.Paste();
                await Task.Delay(PasteSettling, CancellationToken.None);
                return true;
            }
            finally
            {
                await backup.RestoreAsync();
            }
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    /// <summary>Copia a seleção. Devolve vazio se o programa não copiou nada.</summary>
    private static async Task<string> CopyAsync(CancellationToken cancellationToken)
    {
        uint before = GetClipboardSequenceNumber();
        SimulatedKeys.Copy();

        if (!await WaitAsync(() => GetClipboardSequenceNumber() != before, LongestCopy, cancellationToken))
        {
            return "";
        }

        await Task.Delay(CopySettling, cancellationToken);
        return await ClipboardBackup.ReadTextAsync();
    }

    private static async Task<bool> WaitAsync(Func<bool> condition, TimeSpan limit, CancellationToken cancellationToken)
    {
        long start = Stopwatch.GetTimestamp();

        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(start) > limit)
            {
                return false;
            }

            await Task.Delay(CheckInterval, cancellationToken);
        }

        return true;
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    /// <summary>Um número que muda sempre que alguém copia algo.</summary>
    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();
}
