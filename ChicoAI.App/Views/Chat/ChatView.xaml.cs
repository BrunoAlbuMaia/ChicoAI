using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using ChicoAI.App.Models;

namespace ChicoAI.App.Views.Chat;

/// <summary>O painel de chat. Aqui ficam só o foco e a rolagem.</summary>
public partial class ChatView : UserControl
{
    // Alguns pixels de folga ainda contam como estar no fim.
    private const double EndTolerance = 8;

    // Três linhas de texto a cada passo da roda, como no resto do Windows.
    private const double WheelStep = 57;

    private SmoothScroller? _scroller;
    private bool _followsEnd = true;

    public ChatView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibleChanged;
        ((INotifyCollectionChanged)MessageList.Items).CollectionChanged += OnMessagesChanged;
    }

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            // Espera o painel entrar na tela: antes disso, o campo ainda não aceita o teclado.
            Dispatcher.BeginInvoke(() => Keyboard.Focus(Field), DispatcherPriority.Input);
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Quem envia quer ver a própria mensagem, mesmo que estivesse lendo algo antigo.
        if (e.NewItems?[0] is ChatMessage { Author: MessageAuthor.User })
        {
            _followsEnd = true;
        }
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource is not ScrollViewer viewer)
        {
            return;
        }

        _scroller ??= new SmoothScroller(viewer);

        if (e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0)
        {
            if (_followsEnd)
            {
                _scroller.ScrollToEnd();
            }
        }
        else if (!_scroller.IsMoving)
        {
            // A pessoa arrastou a barra: só continua acompanhando se ela estiver no fim.
            _followsEnd = IsAtEnd(viewer.VerticalOffset, viewer);
        }
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_scroller is null)
        {
            return;
        }

        // O touchpad manda frações de um passo, e cada uma anda só a sua parte.
        double destination = _scroller.ScrollBy(-WheelStep * e.Delta / Mouse.MouseWheelDeltaForOneLine);
        _followsEnd = IsAtEnd(destination, _scroller.Viewer);
        e.Handled = true;
    }

    private void OnThumbDragStarted(object sender, DragStartedEventArgs e) => _scroller?.Stop();

    private static bool IsAtEnd(double offset, ScrollViewer viewer) =>
        offset >= viewer.ScrollableHeight - EndTolerance;
}
