using System.Windows;
using System.Windows.Controls;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.App.Views.Config;

/// <summary>As linhas da seção Consumo. Avisa a ViewModel quando aparece e quando some.</summary>
public partial class UsageSectionView : UserControl
{
    private UsageSectionViewModel? _measuring;

    public UsageSectionView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibilityChanged;
    }

    private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // Guarda quem começou a medir, porque ao sair da tela o DataContext já pode ter mudado.
        _measuring?.TrackCancelCommand.Execute(null);
        _measuring = IsVisible ? DataContext as UsageSectionViewModel : null;
        _measuring?.TrackCommand.Execute(null);
    }
}
