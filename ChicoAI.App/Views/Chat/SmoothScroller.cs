using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ChicoAI.App.Views.Chat;

/// <summary>Faz a lista deslizar até o destino, em vez de saltar.</summary>
/// <remarks>O WPF não anima a rolagem. Aqui se anima uma distância, e a lista anda junto com ela.</remarks>
internal sealed class SmoothScroller : UIElement
{
    private static readonly TimeSpan ScrollDuration = TimeSpan.FromMilliseconds(180);

    // Todo movimento começa um quadro adiantado. Sem isso, o touchpad, que manda um aviso
    // por quadro, recomeçaria sempre do zero e a lista só andaria quando ele parasse.
    private static readonly TimeSpan HeadStart = TimeSpan.FromMilliseconds(-16);

    private static readonly DependencyProperty TravelledProperty = DependencyProperty.Register(
        "Travelled",
        typeof(double),
        typeof(SmoothScroller),
        new PropertyMetadata(0.0, (d, e) => ((SmoothScroller)d).OnTravelledChanged((double)e.NewValue)));

    private readonly CubicEase _easing = new() { EasingMode = EasingMode.EaseOut };
    private double _distance;
    private double _travelled;
    private DoubleAnimation? _animation;

    public SmoothScroller(ScrollViewer viewer) => Viewer = viewer;

    public ScrollViewer Viewer { get; }

    public bool IsMoving => _animation is not null;

    /// <summary>Soma a distância ao movimento em andamento e devolve onde ele vai parar.</summary>
    public double ScrollBy(double distance)
    {
        double remaining = IsMoving ? _distance - _travelled : 0;
        double destination = Math.Clamp(Viewer.VerticalOffset + remaining + distance, 0, Viewer.ScrollableHeight);
        MoveTo(destination);

        return destination;
    }

    public void ScrollToEnd()
    {
        // De muito longe, deslizar criaria todas as mensagens do caminho.
        if (Viewer.ScrollableHeight - Viewer.VerticalOffset > Viewer.ViewportHeight)
        {
            Stop();
            Viewer.ScrollToEnd();
        }
        else
        {
            MoveTo(Viewer.ScrollableHeight);
        }
    }

    public void Stop()
    {
        _animation = null;
        BeginAnimation(TravelledProperty, null);
    }

    private void MoveTo(double destination)
    {
        Stop();
        _distance = destination - Viewer.VerticalOffset;
        _travelled = 0;

        if (_distance == 0)
        {
            return;
        }

        if (!SystemParameters.ClientAreaAnimation)
        {
            Viewer.ScrollToVerticalOffset(destination);
            return;
        }

        var animation = new DoubleAnimation(0, _distance, ScrollDuration)
        {
            BeginTime = HeadStart,
            EasingFunction = _easing
        };
        animation.Completed += (_, _) => Finish(animation);
        _animation = animation;
        BeginAnimation(TravelledProperty, animation);
    }

    private void OnTravelledChanged(double travelled)
    {
        if (IsMoving)
        {
            Advance(travelled);
        }
    }

    private void Finish(DoubleAnimation animation)
    {
        // Um movimento mais novo pode ter tomado o lugar deste.
        if (ReferenceEquals(animation, _animation))
        {
            Advance(_distance);
            Stop();
        }
    }

    // Anda só o que falta desde o último quadro, a partir de onde a lista está. O WPF estima a altura
    // das mensagens fora da tela e, ao corrigi-la, muda a posição: um destino fixo faria a lista saltar.
    private void Advance(double travelled)
    {
        double step = travelled - _travelled;
        _travelled = travelled;
        Viewer.ScrollToVerticalOffset(Viewer.VerticalOffset + step);
    }
}
