using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ChicoAI.App.Views.Config;

/// <summary>O painel de configurações: cabeçalho, menu e conteúdo da seção.</summary>
public partial class ConfigView : UserControl
{
    private static readonly Duration FadeDuration = TimeSpan.FromMilliseconds(150);

    public ConfigView()
    {
        InitializeComponent();
    }

    private void OnSectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Respeita a opção do Windows que desliga os efeitos de animação.
        if (SystemParameters.ClientAreaAnimation)
        {
            SectionContent.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeDuration));
        }
    }
}
