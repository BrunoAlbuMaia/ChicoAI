using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChicoAI.App.ViewModels;

/// <summary>Um quadro da grade: um app ou o "Adicionar".</summary>
public sealed partial class AppTileViewModel : ObservableObject
{
    private readonly IAppIcons? _icons;
    private byte[]? _icon;
    private bool _iconRequested;

    public AppTileViewModel(AppEntry app, IAppIcons icons)
    {
        App = app;
        Name = app.Name;
        _icons = icons;
    }

    /// <summary>O quadro "Adicionar".</summary>
    public AppTileViewModel()
    {
        Name = "Adicionar";
    }

    /// <summary>O app deste quadro, ou nulo no "Adicionar".</summary>
    public AppEntry? App { get; }

    public string Name { get; }

    public bool IsAdd => App is null;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>O ícone em PNG. É pedido só quando a tela mostra o quadro e, até chegar, é nulo.</summary>
    public byte[]? Icon
    {
        get
        {
            if (!_iconRequested && App is not null && _icons is not null)
            {
                _iconRequested = true;
                _ = LoadIconAsync(App, _icons);
            }

            return _icon;
        }
    }

    private async Task LoadIconAsync(AppEntry app, IAppIcons icons)
    {
        _icon = await icons.GetAsync(app);
        OnPropertyChanged(nameof(Icon));
    }
}
