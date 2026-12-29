using System.Windows;

namespace ChicoAI.App.Views;

/// <summary>Medidas da pílula e do painel, usadas pela janela, pelo XAML e pelas animações.</summary>
public static class IslandMetrics
{
    public const double PillWidth = 120;
    public const double PillHeight = 34;
    public const double PillRadius = 17;

    public const double ListeningPillWidth = 144;

    public const double ExpandedPillWidth = 320;
    public const double ExpandedPillHeight = 60;
    public const double ExpandedPillRadius = 30;

    public const double PanelWidth = 760;
    public const double PanelHeight = 500;
    public const double PanelRadius = 32;

    public const double ChatWidth = 360;
    public const double ChatHeight = 480;
    private const double ChatMargin = 16;
    public const double ChatBubbleMaxWidth = (ChatWidth - 2 * ChatMargin) * 0.85;

    public const double TranslatorWidth = ChatWidth;

    // A altura acompanha o texto. A mínima é a do painel vazio.
    public const double TranslatorMinHeight = 296;
    public const double TranslatorMaxHeight = ChatHeight;

    // Também acompanham o conteúdo. Estas alturas só valem até o painel ser medido pela primeira vez.
    public const double ReminderWidth = ChatWidth;
    public const double ReminderMinHeight = 275;
    public const double ReminderMaxHeight = ChatHeight;
    public const double AlertMinHeight = 187;

    public const double SearchWidth = 520;
    public const double SearchMinHeight = 260;
    public const double SearchMaxHeight = ChatHeight;

    public const double SmallScale = 0.85;
    public const double MaxScale = 1.25;

    // Folga para a animação passar do ponto e voltar sem ser cortada pela janela.
    private const double PillHorizontalMargin = 12;
    private const double PillVerticalMargin = 8;

    public static readonly Thickness ChatPadding = new(ChatMargin);

    // Os olhos têm o próprio tamanho em repouso, 14 x 22, no EyesControl.
    public static readonly Size OpenEyeSize = new(16, 22);
    public static readonly Size ChatEyeSize = new(14, 18);

    // A janela pequena comporta a pílula no maior tamanho, centralizada no palco.
    public const double SmallWidth = PanelWidth / 2 + (ExpandedPillWidth / 2 + PillHorizontalMargin) * MaxScale;
    // A janela é presa à esquerda do palco, e a busca fica no centro dele.
    public const double SearchWindowWidth = (PanelWidth + SearchWidth) / 2;
    public const double SmallHeight = (ExpandedPillHeight + PillVerticalMargin) * MaxScale;
}
