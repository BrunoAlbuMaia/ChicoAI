using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.App.Views.Config;

/// <summary>As linhas da seção Gastos. Avisa a ViewModel quando aparece e quando some.</summary>
public partial class SpendingSectionView : UserControl
{
    private SpendingSectionViewModel? _loading;

    public SpendingSectionView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibilityChanged;
    }

    private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // Guarda quem começou a buscar, porque ao sair da tela o DataContext já pode ter mudado.
        _loading?.LoadCancelCommand.Execute(null);
        _loading = IsVisible ? DataContext as SpendingSectionViewModel : null;
        _loading?.LoadCommand.Execute(null);
    }

    private void OnLimitLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        LimitField.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
}
