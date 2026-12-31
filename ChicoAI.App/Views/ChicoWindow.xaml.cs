using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ChicoAI.App.Models;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.App.Views;

/// <summary>Janela transparente que hospeda o Chico, flutuando no topo da tela.</summary>
public partial class ChicoWindow : Window
{
    private readonly ChicoViewModel _viewModel;
    private readonly IslandAnimator _animator;
    private readonly IslandDrag _drag;
    private readonly ShortcutsSectionViewModel _shortcuts;
    private readonly List<GlobalHotkey> _hotkeys = [];
    private AppSettings _appliedSettings;

    public ChicoWindow(ChicoViewModel viewModel, ShortcutsSectionViewModel shortcuts)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _shortcuts = shortcuts;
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
        ListenWhenFocused(_shortcuts.Back, _viewModel.GoBackCommand);
        ListenEverywhere(_shortcuts.Voice, null, _viewModel.ToggleVoiceCommand);
        ListenEverywhere(_shortcuts.ToEnglish, null, _viewModel.TranslateSelectionToEnglishCommand);
        ListenEverywhere(_shortcuts.ToPortuguese, null, _viewModel.TranslateSelectionToPortugueseCommand);
        ListenEverywhere(_shortcuts.Translator, WindowMode.Translator, _viewModel.ToggleTranslatorCommand);
        ListenEverywhere(_shortcuts.Reminder, WindowMode.Reminder, _viewModel.ToggleReminderCommand);
        ListenEverywhere(_shortcuts.Search, WindowMode.Search, _viewModel.ToggleSearchCommand);
        ListenEverywhere(_shortcuts.Chat, WindowMode.Chat, _viewModel.ToggleChatCommand);
        ListenEverywhere(_shortcuts.Config, WindowMode.Config, _viewModel.ToggleConfigCommand);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        _viewModel.ClickOutsideCommand.Execute(null);
    }

    protected override void OnClosed(EventArgs e)
    {
        _hotkeys.ForEach(hotkey => hotkey.Dispose());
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
            // Com o teclado aqui, o Esc desiste, e o Windows deixa o app pedido abrir na frente.
            if (_viewModel.State is AgentState.Listening)
            {
                Activate();
            }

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
        if (_viewModel.IsPanelOpen)
        {
            WindowFraming.MakeRoomForPanel(this, _viewModel.Mode, _appliedSettings.TopOffset);

            // Aberto pelo ícone da bandeja, o painel ainda não teria o teclado, e o Esc não funcionaria.
            // O alerta se abre sozinho, e pedir o teclado o tiraria de quem está escrevendo em outro programa.
            if (_viewModel.Mode is not WindowMode.Alert && _viewModel.TakesKeyboard)
            {
                Activate();
            }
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
        if (_appliedSettings.Size != previous.Size && !_viewModel.IsPanelOpen)
        {
            _animator.UpdateScale(_appliedSettings.Size);
        }
    }

    private bool CanDrag() => !_viewModel.IsPanelOpen && _appliedSettings.CanDrag;

    private void RegisterInteraction() => _viewModel.RegisterInteractionCommand.Execute(null);

    private void OnAnimationCompleted(object? sender, EventArgs e) =>
        WindowFraming.ReleaseRoom(this, Island, IslandScale, _viewModel.Mode);

    private static (ModifierKeys Modifier, Key Key) KeysOf(ShortcutViewModel shortcut) =>
        (Enum.Parse<ModifierKeys>(shortcut.Shortcut.Modifier), Enum.Parse<Key>(shortcut.Shortcut.Key));

    private void ListenWhenFocused(ShortcutViewModel shortcut, ICommand command)
    {
        var (modifier, key) = KeysOf(shortcut);
        InputBindings.Add(new KeyBinding { Modifiers = modifier, Key = key, Command = command });
    }

    private void ListenEverywhere(ShortcutViewModel shortcut, WindowMode? panel, ICommand toggle)
    {
        var (modifier, key) = KeysOf(shortcut);
        var hotkey = new GlobalHotkey(this, modifier, key, () => OnHotkey(panel, toggle));
        _hotkeys.Add(hotkey);
        shortcut.IsTaken = !hotkey.IsRegistered;

        // Só vale se outro programa já tiver tomado o atalho. Senão, quem recebe a tecla é o GlobalHotkey.
        ListenWhenFocused(shortcut, toggle);
    }

    private void OnHotkey(WindowMode? panel, ICommand toggle)
    {
        // Aberto, mas atrás de outro programa: a pessoa quer voltar a escrever nele, e não fechá-lo.
        if (_viewModel.Mode == panel && !IsActive)
        {
            Activate();
        }
        else
        {
            toggle.Execute(null);
        }
    }

    private void OnFittedPanelSizeChanged(object sender, SizeChangedEventArgs e) =>
        _animator.FitPanel((WindowMode)((FrameworkElement)sender).Tag, e.NewSize.Height);

    private void OnIslandMouseEnter(object sender, MouseEventArgs e) => RegisterInteraction();

    private void OnIslandMouseDown(object sender, MouseButtonEventArgs e) => _drag.OnPressed(e);

    private void OnIslandMouseMove(object sender, MouseEventArgs e) => _drag.OnMoved(e);

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();
}
