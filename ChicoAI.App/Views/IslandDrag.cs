using System.Windows;
using System.Windows.Input;

namespace ChicoAI.App.Views;

/// <summary>Reconhece o arrasto da pílula e só move a janela depois de alguns pixels.</summary>
internal sealed class IslandDrag
{
    private readonly Window _window;
    private readonly Func<bool> _canDrag;
    private readonly Action _registerInteraction;
    private Point _pressedAt;

    public IslandDrag(Window window, Func<bool> canDrag, Action registerInteraction)
    {
        _window = window;
        _canDrag = canDrag;
        _registerInteraction = registerInteraction;
    }

    public void OnPressed(MouseButtonEventArgs e) => _pressedAt = e.GetPosition(_window);

    public void OnMoved(MouseEventArgs e)
    {
        // Só arrasta se o botão do mouse foi pressionado aqui.
        if (e.LeftButton != MouseButtonState.Pressed
            || Mouse.Captured is null
            || !_canDrag())
        {
            return;
        }

        // Um tremor de poucos pixels ainda é um clique.
        Vector distance = e.GetPosition(_window) - _pressedAt;
        bool dragged = Math.Abs(distance.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(distance.Y) >= SystemParameters.MinimumVerticalDragDistance;

        if (dragged)
        {
            // Solta o botão da pílula, para o fim do arrasto não contar como clique.
            Mouse.Capture(null);
            _window.DragMove();
            _registerInteraction();
        }
    }
}
