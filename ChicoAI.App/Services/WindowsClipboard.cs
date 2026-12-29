using System.Runtime.InteropServices;
using System.Windows;

namespace ChicoAI.App.Services;

/// <summary>Copia para a área de transferência do Windows.</summary>
public sealed class WindowsClipboard : IClipboard
{
    public bool TryCopy(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            // Só um programa por vez pode usá-la, e o Windows recusa os outros.
            return false;
        }
    }
}
