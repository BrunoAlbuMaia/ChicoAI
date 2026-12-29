using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ChicoAI.App.Views;

/// <summary>Um atalho que funciona em qualquer programa, enquanto o Chico estiver aberto.</summary>
/// <remarks>Quem avisa é o Windows, então nada roda enquanto a tecla não é apertada.</remarks>
internal sealed class GlobalHotkey : IDisposable
{
    // Valores definidos pelo Windows.
    private const int HotkeyMessage = 0x0312;
    private const uint NoRepeat = 0x4000;

    // O Windows separa os atalhos da janela por um número, e cada um precisa do seu.
    private static int _lastId;

    private readonly int _id = Interlocked.Increment(ref _lastId);

    private readonly HwndSource _source;
    private readonly Action _pressed;

    /// <summary>Pede o atalho ao Windows. Se outro programa já o usa, ele continua com o outro.</summary>
    public GlobalHotkey(Window window, ModifierKeys modifiers, Key key, Action pressed)
    {
        _pressed = pressed;
        _source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!;
        _source.AddHook(OnMessage);

        // Os valores de ModifierKeys são os mesmos do Windows.
        uint virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        IsRegistered = RegisterHotKey(_source.Handle, _id, (uint)modifiers | NoRepeat, virtualKey);
    }

    /// <summary>Falso se outro programa chegou primeiro.</summary>
    public bool IsRegistered { get; }

    public void Dispose()
    {
        _source.RemoveHook(OnMessage);

        if (IsRegistered)
        {
            UnregisterHotKey(_source.Handle, _id);
        }
    }

    private nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == HotkeyMessage && wParam == _id)
        {
            handled = true;
            _pressed();
        }

        return 0;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, int id);
}
