using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ChicoAI.App.ViewModels;

namespace ChicoAI.App.Views.Search;

/// <summary>O painel da busca rápida. Aqui ficam só o foco, a rolagem até o escolhido e quando há menu.</summary>
public partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibleChanged;
        DataContextChanged += OnDataContextChanged;
    }

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            FocusField();
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is SearchViewModel previous)
        {
            previous.PropertyChanged -= OnSearchChanged;
        }

        if (e.NewValue is SearchViewModel current)
        {
            current.PropertyChanged += OnSearchChanged;
        }
    }

    private void OnSearchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SearchViewModel.SelectedRow))
        {
            // Espera as linhas novas entrarem na tela.
            Dispatcher.BeginInvoke(ScrollToSelected, DispatcherPriority.Loaded);
        }
        else if (e.PropertyName is nameof(SearchViewModel.IsAdding))
        {
            // Um botão clicado some e levaria o teclado com ele.
            FocusField();
        }
    }

    // Espera o painel entrar na tela: antes disso, o campo ainda não aceita o teclado.
    private void FocusField() => Dispatcher.BeginInvoke(() => Keyboard.Focus(Field), DispatcherPriority.Input);

    private void ScrollToSelected()
    {
        if (DataContext is SearchViewModel { SelectedRow: >= 0 } search
            && search.SelectedRow < AppGrid.Items.Count
            && FindPanel(AppGrid) is { } panel)
        {
            panel.BringIndexIntoViewPublic(search.SelectedRow);
        }
    }

    // Só um favorito tem o que remover.
    private void OnTileMenuOpening(object sender, ContextMenuEventArgs e) =>
        e.Handled = DataContext is SearchViewModel { IsAdding: true } or SearchViewModel { IsAnswering: true }
            || ((FrameworkElement)sender).DataContext is AppTileViewModel { IsAdd: true };

    private static VirtualizingStackPanel? FindPanel(DependencyObject parent)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);

            if ((child as VirtualizingStackPanel ?? FindPanel(child)) is { } panel)
            {
                return panel;
            }
        }

        return null;
    }
}
