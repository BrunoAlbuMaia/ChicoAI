using System.Windows;
using System.Windows.Media;
using ChicoAI.App.Models;

namespace ChicoAI.App.Views;

/// <summary>Cuida da posição e do tamanho da janela na tela.</summary>
internal static class WindowFraming
{
    public static void SetUp(Window window, FrameworkElement stage)
    {
        stage.Width = IslandMetrics.PanelWidth;
        Shrink(window);
    }

    public static void Shrink(Window window)
    {
        window.Width = IslandMetrics.SmallWidth;
        window.Height = IslandMetrics.SmallHeight;
    }

    public static void MoveToTop(Window window, double topOffset)
    {
        window.Left = (SystemParameters.PrimaryScreenWidth - IslandMetrics.PanelWidth) / 2;

        // A área de trabalho evita cobrir a barra de tarefas, se ela estiver em cima.
        window.Top = SystemParameters.WorkArea.Top + topOffset;
    }

    public static void MakeRoomForConfig(Window window, double topOffset)
    {
        // O painel é grande demais para abrir de onde o Chico possa ter sido arrastado.
        MoveToTop(window, topOffset);
        window.Width = IslandMetrics.PanelWidth;
        window.Height = IslandMetrics.PanelHeight;
    }

    public static void ReleaseRoom(Window window, FrameworkElement island, ScaleTransform scale, WindowMode mode)
    {
        // Espera a pílula caber na janela pequena: um clique rápido pode ter mudado a animação.
        bool fits = island.ActualWidth * scale.ScaleX <= 2 * (IslandMetrics.SmallWidth - IslandMetrics.PanelWidth / 2)
            && island.ActualHeight * scale.ScaleY <= IslandMetrics.SmallHeight;

        if (mode is not WindowMode.Config && fits)
        {
            Shrink(window);
        }
    }
}
