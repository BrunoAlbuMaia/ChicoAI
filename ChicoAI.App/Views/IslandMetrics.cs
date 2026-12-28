namespace ChicoAI.App.Views;

/// <summary>Medidas da pílula e do painel, usadas pela janela, pelo XAML e pelas animações.</summary>
public static class IslandMetrics
{
    public const double PillWidth = 120;
    public const double PillHeight = 34;
    public const double PillRadius = 17;

    public const double ListeningPillWidth = 144;

    public const double ExpandedPillWidth = 240;
    public const double ExpandedPillHeight = 52;
    public const double ExpandedPillRadius = 26;

    public const double PanelWidth = 760;
    public const double PanelHeight = 500;
    public const double PanelRadius = 32;

    public const double SmallScale = 0.85;
    public const double MaxScale = 1.25;

    // Folga para a animação passar do ponto e voltar sem ser cortada pela janela.
    private const double PillHorizontalMargin = 12;
    private const double PillVerticalMargin = 8;

    // A janela pequena comporta a pílula no maior tamanho, centralizada no palco.
    public const double SmallWidth = PanelWidth / 2 + (ExpandedPillWidth / 2 + PillHorizontalMargin) * MaxScale;
    public const double SmallHeight = (ExpandedPillHeight + PillVerticalMargin) * MaxScale;
}
