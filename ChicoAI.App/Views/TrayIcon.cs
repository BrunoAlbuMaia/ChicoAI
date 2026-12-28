using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using ChicoAI.App.ViewModels;
using Forms = System.Windows.Forms;

namespace ChicoAI.App.Views;

/// <summary>O ícone perto do relógio e o menu dele.</summary>
/// <remarks>O WPF não tem esse ícone. Ele vem do Windows Forms, mas o menu é do WPF, com o visual do Chico.</remarks>
public sealed class TrayIcon : IDisposable
{
    private static readonly Uri IconUri = new("pack://application:,,,/ChicoAI.App;component/Assets/chico.ico");

    private readonly ChicoViewModel _viewModel;
    private readonly Forms.NotifyIcon _icon;
    private readonly MenuItem _visibilityItem;
    private readonly MenuItem _exitItem;
    private readonly ContextMenu _menu;

    public TrayIcon(ChicoViewModel viewModel)
    {
        _viewModel = viewModel;
        _viewModel.PropertyChanged += OnViewModelChanged;

        _visibilityItem = new MenuItem { Command = viewModel.ToggleVisibilityCommand };
        _exitItem = new MenuItem { Header = "Sair" };
        _exitItem.Click += OnExitClick;

        _menu = new ContextMenu
        {
            Placement = PlacementMode.MousePoint,
            Items =
            {
                _visibilityItem,
                new MenuItem { Header = "Configurações", Command = viewModel.OpenConfigCommand },
                _exitItem
            }
        };
        _menu.Opened += OnMenuOpened;

        _icon = new Forms.NotifyIcon { Text = "Chico", Icon = LoadIcon(), Visible = true };
        _icon.MouseClick += OnIconClick;

        UpdateText();
    }

    public void Dispose()
    {
        _viewModel.PropertyChanged -= OnViewModelChanged;
        _exitItem.Click -= OnExitClick;
        _menu.Opened -= OnMenuOpened;
        _icon.MouseClick -= OnIconClick;
        _menu.IsOpen = false;

        // Sem isto, o ícone continuaria perto do relógio depois de o programa fechar.
        _icon.Visible = false;
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }

    private static System.Drawing.Icon LoadIcon()
    {
        using var file = Application.GetResourceStream(IconUri).Stream;
        return new System.Drawing.Icon(file, Forms.SystemInformation.SmallIconSize);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChicoViewModel.IsVisible))
        {
            UpdateText();
        }
    }

    private void UpdateText() =>
        _visibilityItem.Header = _viewModel.IsVisible ? "Esconder" : "Mostrar";

    private void OnIconClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button is Forms.MouseButtons.Left)
        {
            _viewModel.ToggleVisibilityCommand.Execute(null);
        }
        else if (e.Button is Forms.MouseButtons.Right)
        {
            _menu.IsOpen = true;
        }
    }

    private void OnExitClick(object? sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        // O Windows só fecha o menu ao clicar fora se ele estiver em primeiro plano.
        if (PresentationSource.FromVisual(_menu) is HwndSource window)
        {
            SetForegroundWindow(window.Handle);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);
}
