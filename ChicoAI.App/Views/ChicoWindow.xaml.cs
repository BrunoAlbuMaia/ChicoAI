using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ChicoAI.App.Models;
using ChicoAI.App.ViewModels;

namespace ChicoAI.App.Views;

/// <summary>Janela transparente que hospeda o Chico, flutuando no topo da tela.</summary>
public partial class ChicoWindow : Window
{
    private readonly ChicoViewModel _viewModel;
    private readonly IslandAnimator _animator;
    private readonly IslandDrag _drag;
    private AppSettings _appliedSettings;

    public ChicoWindow(ChicoViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelChanged;

        _appliedSettings = viewModel.Settings;
        _animator = new IslandAnimator(this, IslandScale, _appliedSettings.Size);
        _animator.Completed += OnAnimationCompleted;
        _drag = new IslandDrag(this, CanDrag, RegisterInteraction);

        WindowFraming.SetUp(this, Stage);
        WindowFraming.MoveToTop(this, _appliedSettings.TopOffset);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowStyling.HideFromAltTab(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= OnViewModelChanged;
        _animator.Completed -= OnAnimationCompleted;
        _animator.Detach();
        base.OnClosed(e);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChicoViewModel.Mode) or nameof(ChicoViewModel.State))
        {
            UpdateIsland();
        }
        else if (e.PropertyName is nameof(ChicoViewModel.Settings))
        {
            ApplySettings();
        }
        else if (e.PropertyName is nameof(ChicoViewModel.IsVisible))
        {
            ApplyVisibility();
        }
    }

    private void ApplyVisibility()
    {
        if (_viewModel.IsVisible)
        {
            Show();
        }
        else
        {
            Hide();

            // Ninguém vê o resto da animação, então vai direto para o fim.
            // Escondida, a janela não recebe o aviso de que a animação terminou.
            _animator.SkipToEnd();
            WindowFraming.Shrink(this);
        }
    }

    private void UpdateIsland()
    {
        if (_viewModel.Mode is WindowMode.Config && !_animator.IsOpeningConfig)
        {
            WindowFraming.MakeRoomForConfig(this, _appliedSettings.TopOffset);

            // Aberto pelo ícone da bandeja, o painel ainda não teria o teclado, e o Esc não funcionaria.
            Activate();
        }

        _animator.Update(_viewModel.Mode, _viewModel.State, _appliedSettings.Size);
    }

    private void ApplySettings()
    {
        AppSettings previous = _appliedSettings;
        _appliedSettings = _viewModel.Settings;

        // Só mexe no que mudou: trocar outra opção não pode tirar do lugar um Chico arrastado.
        if (_appliedSettings.TopOffset != previous.TopOffset)
        {
            WindowFraming.MoveToTop(this, _appliedSettings.TopOffset);
        }

        // Com o painel aberto, o tamanho novo aparece quando ele voltar a ser pílula.
        if (_appliedSettings.Size != previous.Size && _viewModel.Mode is not WindowMode.Config)
        {
            _animator.UpdateScale(_appliedSettings.Size);
        }
    }

    private bool CanDrag() =>
        _viewModel.Mode is not WindowMode.Config && _appliedSettings.CanDrag;

    private void RegisterInteraction() => _viewModel.RegisterInteractionCommand.Execute(null);

    private void OnAnimationCompleted(object? sender, EventArgs e) =>
        WindowFraming.ReleaseRoom(this, Island, IslandScale, _viewModel.Mode);

    private void OnIslandMouseEnter(object sender, MouseEventArgs e) => RegisterInteraction();

    private void OnIslandMouseDown(object sender, MouseButtonEventArgs e) => _drag.OnPressed(e);

    private void OnIslandMouseMove(object sender, MouseEventArgs e) => _drag.OnMoved(e);

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();
}
