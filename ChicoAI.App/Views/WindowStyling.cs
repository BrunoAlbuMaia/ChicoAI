using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ChicoAI.App.Views;

/// <summary>Ajusta estilos do Windows que o WPF não oferece diretamente.</summary>
internal static class WindowStyling
{
    // Valores definidos pelo Windows.
    private const int ExtendedStyle = -20;
    private const int ToolWindow = 0x80;

    /// <summary>Tira a janela do Alt+Tab; ShowInTaskbar só tira da barra de tarefas.</summary>
    public static void HideFromAltTab(Window window)
    {
        nint handle = new WindowInteropHelper(window).Handle;
        int style = GetWindowLong(handle, ExtendedStyle);
        SetWindowLong(handle, ExtendedStyle, style | ToolWindow);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint window, int index, int value);
}
