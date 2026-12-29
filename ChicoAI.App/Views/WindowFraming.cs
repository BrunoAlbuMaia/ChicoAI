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

    public static void MakeRoomForPanel(Window window, WindowMode mode, double topOffset)
    {
        // Um painel é grande demais para abrir de onde o Chico possa ter sido arrastado.
        MoveToTop(window, topOffset);

        // Só cresce: vindo de um painel maior, encolher agora cortaria a animação.
        Size needed = SizeFor(mode);
        window.Width = Math.Max(window.Width, needed.Width);
        window.Height = Math.Max(window.Height, needed.Height);
    }

    public static void ReleaseRoom(Window window, FrameworkElement island, ScaleTransform scale, WindowMode mode)
    {
        Size needed = SizeFor(mode);

        // Espera a ilha caber no tamanho novo: um clique rápido pode ter mudado a animação.
        bool fits = island.ActualWidth * scale.ScaleX <= 2 * (needed.Width - IslandMetrics.PanelWidth / 2)
            && island.ActualHeight * scale.ScaleY <= needed.Height;

        if (fits)
        {
            window.Width = needed.Width;
            window.Height = needed.Height;
        }
    }

    private static Size SizeFor(WindowMode mode) => mode switch
    {
        WindowMode.Config => new Size(IslandMetrics.PanelWidth, IslandMetrics.PanelHeight),

        WindowMode.Search => new Size(IslandMetrics.SearchWindowWidth, IslandMetrics.SearchMaxHeight),

        // Estes são mais estreitos que a pílula aberta no maior tamanho, então só precisam de altura.
        WindowMode.Chat => new Size(IslandMetrics.SmallWidth, IslandMetrics.ChatHeight),

        // Já com a altura máxima: a janela não muda de tamanho com o conteúdo.
        WindowMode.Translator or WindowMode.Reminder or WindowMode.Alert => new Size(IslandMetrics.SmallWidth, IslandMetrics.TranslatorMaxHeight),
        _ => new Size(IslandMetrics.SmallWidth, IslandMetrics.SmallHeight)
    };
}
