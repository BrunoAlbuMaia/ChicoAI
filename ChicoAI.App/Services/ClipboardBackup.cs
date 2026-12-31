using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace ChicoAI.App.Services;

/// <summary>Guarda o que está na área de transferência, para devolver depois que o Chico a usar.</summary>
internal sealed class ClipboardBackup
{
    private const int Attempts = 10;

    // O Windows entende estes nomes: o que o Chico põe não aparece no histórico do Win+V nem vai para outros aparelhos.
    private const string OutOfMonitors = "ExcludeClipboardContentFromMonitorProcessing";
    private const string OutOfHistory = "CanIncludeInClipboardHistory";
    private const string OutOfCloud = "CanUploadToCloudClipboard";

    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(30);

    private static readonly string[] Formats =
        [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, DataFormats.FileDrop, DataFormats.Bitmap];

    private readonly DataObject? _content;

    private ClipboardBackup(DataObject? content) => _content = content;

    /// <exception cref="ExternalException">Outro programa não largou a área de transferência.</exception>
    public static async Task<ClipboardBackup> TakeAsync()
    {
        DataObject? content = null;
        await RetryAsync(() => content = CopyOf(Clipboard.GetDataObject()));
        return new ClipboardBackup(content);
    }

    /// <exception cref="ExternalException">Outro programa não largou a área de transferência.</exception>
    public static async Task<string> ReadTextAsync()
    {
        string text = "";
        await RetryAsync(() => text = Clipboard.ContainsText() ? Clipboard.GetText() : "");
        return text;
    }

    /// <exception cref="ExternalException">Outro programa não largou a área de transferência.</exception>
    public static Task PutTextAsync(string text)
    {
        var content = new DataObject();
        content.SetData(DataFormats.UnicodeText, text);
        return PutAsync(content);
    }

    public async Task RestoreAsync()
    {
        try
        {
            await (_content is null ? RetryAsync(Clipboard.Clear) : PutAsync(_content));
        }
        catch (ExternalException)
        {
            // Outro programa está usando a área de transferência, e o que ele puser vale mais que o antigo.
        }
    }

    private static DataObject? CopyOf(IDataObject? current)
    {
        if (current is null)
        {
            return null;
        }

        var copy = new DataObject();
        bool isEmpty = true;

        foreach (string format in Formats)
        {
            if (current.GetDataPresent(format) && current.GetData(format) is { } data)
            {
                copy.SetData(format, data);
                isEmpty = false;
            }
        }

        return isEmpty ? null : copy;
    }

    private static Task PutAsync(DataObject content)
    {
        foreach (string name in (string[])[OutOfMonitors, OutOfHistory, OutOfCloud])
        {
            // Quatro bytes zerados são o "não" que o Windows espera.
            content.SetData(name, new MemoryStream(new byte[sizeof(int)]));
        }

        return RetryAsync(() => Clipboard.SetDataObject(content, copy: true));
    }

    // Só um programa por vez pode usá-la, e quase sempre ele a larga logo.
    private static async Task RetryAsync(Action use)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                use();
                return;
            }
            catch (ExternalException) when (attempt < Attempts)
            {
                await Task.Delay(RetryDelay);
            }
        }
    }
}
