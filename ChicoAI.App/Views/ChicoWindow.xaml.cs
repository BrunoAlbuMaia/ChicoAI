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
    private GlobalHotkey? _translatorHotkey;
    private AppSettings _appliedSettings;

    // Os painéis ficam presos no topo e não mudam de tamanho.
    private bool IsPanelOpen => _viewModel.Mode is WindowMode.Chat or WindowMode.Translator or WindowMode.Config;

    public ChicoWindow(ChicoViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelChanged;

        _appliedSettings = viewModel.Settings;
        _animator = new IslandAnimator(this, Island, IslandScale, _appliedSettings.Size);
        _animator.Completed += OnAnimationCompleted;
        _drag = new IslandDrag(this, CanDrag, RegisterInteraction);

        WindowFraming.SetUp(this, Stage);
        WindowFraming.MoveToTop(this, _appliedSettings.TopOffset);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowStyling.HideFromAltTab(this);
        _translatorHotkey = new GlobalHotkey(this, ModifierKeys.Alt, Key.T, OnTranslatorHotkey);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        _viewModel.ClickOutsideCommand.Execute(null);
    }

    protected override void OnClosed(EventArgs e)
    {
        _translatorHotkey?.Dispose();
        _viewModel.PropertyChanged -= OnViewModelChanged;
        _animator.Completed -= OnAnimationCompleted;
        _animator.Detach();
        base.OnClosed(e);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChicoViewModel.Mode))
        {
            PrepareForMode();
            UpdateIsland();
        }
        else if (e.PropertyName is nameof(ChicoViewModel.State))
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

    private void PrepareForMode()
    {
        if (IsPanelOpen)
        {
            WindowFraming.MakeRoomForPanel(this, _viewModel.Mode, _appliedSettings.TopOffset);

            // Aberto pelo ícone da bandeja, o painel ainda não teria o teclado, e o Esc não funcionaria.
            Activate();
        }
    }

    private void UpdateIsland() =>
        _animator.Update(_viewModel.Mode, _viewModel.State, _appliedSettings.Size);

    private void ApplySettings()
    {
        AppSettings previous = _appliedSettings;
        _appliedSettings = _viewModel.Settings;

        // Só mexe no que mudou: trocar outra opção não pode tirar do lugar um Chico arrastado.
        if (_appliedSettings.TopOffset != previous.TopOffset)
        {
            WindowFraming.MoveToTop(this, _appliedSettings.TopOffset);
        }

        // Com um painel aberto, o tamanho novo aparece quando ele voltar a ser pílula.
        if (_appliedSettings.Size != previous.Size && !IsPanelOpen)
        {
            _animator.UpdateScale(_appliedSettings.Size);
        }
    }

    private bool CanDrag() => !IsPanelOpen && _appliedSettings.CanDrag;

    private void RegisterInteraction() => _viewModel.RegisterInteractionCommand.Execute(null);

    private void OnAnimationCompleted(object? sender, EventArgs e) =>
        WindowFraming.ReleaseRoom(this, Island, IslandScale, _viewModel.Mode);

    private void OnTranslatorHotkey()
    {
        // Aberto, mas atrás de outro programa: a pessoa quer voltar a escrever nele, e não fechá-lo.
        if (_viewModel.Mode is WindowMode.Translator && !IsActive)
        {
            Activate();
        }
        else
        {
            _viewModel.ToggleTranslatorCommand.Execute(null);
        }
    }

    private void OnTranslatorSizeChanged(object sender, SizeChangedEventArgs e) =>
        _animator.FitTranslator(e.NewSize.Height);

    private void OnIslandMouseEnter(object sender, MouseEventArgs e) => RegisterInteraction();

    private void OnIslandMouseDown(object sender, MouseButtonEventArgs e) => _drag.OnPressed(e);

    private void OnIslandMouseMove(object sender, MouseEventArgs e) => _drag.OnMoved(e);

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();
}
