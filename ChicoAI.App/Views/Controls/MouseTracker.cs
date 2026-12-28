using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace ChicoAI.App.Views.Controls;

/// <summary>Avisa quando o mouse muda de lugar, em qualquer ponto da tela.</summary>
/// <remarks>Lê só a posição. O WPF só a informa quando o mouse está sobre a janela.</remarks>
public sealed class MouseTracker
{
    private static readonly TimeSpan ReadInterval = TimeSpan.FromMilliseconds(100);

    private readonly DispatcherTimer _timer = new() { Interval = ReadInterval };
    private NativePoint? _lastPosition;

    public MouseTracker()
    {
        _timer.Tick += (_, _) => CheckPosition();
    }

    /// <summary>Ocorre quando a posição muda. O ponto está em pixels da tela.</summary>
    public event Action<Point>? Moved;

    public void Start()
    {
        // Esquece a posição antiga, para avisar logo onde o mouse está.
        _lastPosition = null;
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void CheckPosition()
    {
        if (!GetCursorPos(out NativePoint position) || position == _lastPosition)
        {
            return;
        }

        _lastPosition = position;
        Moved?.Invoke(new Point(position.X, position.Y));
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint position);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativePoint(int X, int Y);
}
