using System.Globalization;
using System.IO;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda a busca rápida: o texto, os favoritos que combinam, o escolhido e a escolha de um app novo.</summary>
public sealed partial class SearchViewModel : ObservableObject
{
    /// <summary>Quantos quadros há em cada linha da grade.</summary>
    public const int Columns = 4;

    // Quanto cada seta anda na grade. Aqui, para a tela não repetir o número de colunas.
    public const int Left = -1;
    public const int Right = 1;
    public const int Up = -Columns;
    public const int Down = Columns;

    private const string LoadingMessage = "Procurando os apps...";
    private const string NoFavoritesMessage = "Você ainda não tem apps favoritos.";
    private const string NoFavoriteFoundMessage = "Nenhum app favorito com esse nome";
    private const string NoAppFoundMessage = "Nenhum app com esse nome";
    private const string NoAppsMessage = "Não consegui listar os apps. Use Escolher arquivo.";
    private const string SaveFailedMessage = "Não consegui gravar os favoritos. Esta mudança se perde se o Chico fechar.";

    private readonly IFavoritesStorage _storage;
    private readonly IAppCatalog _catalog;
    private readonly IAppLauncher _launcher;
    private readonly IAppIcons _icons;
    private readonly IFilePicker _filePicker;
    private readonly AppTileViewModel _addTile = new();
    private readonly List<AppTileViewModel> _favorites;
    private List<AppTileViewModel> _installed = [];
    private List<AppTileViewModel> _shown = [];
    private List<AppTileViewModel> _options = [];
    private string _answer = "";
    private bool _isLoading;

    public SearchViewModel(
        IFavoritesStorage storage,
        IAppCatalog catalog,
        IAppLauncher launcher,
        IAppIcons icons,
        IFilePicker filePicker)
    {
        _storage = storage;
        _catalog = catalog;
        _launcher = launcher;
        _icons = icons;
        _filePicker = filePicker;
        _favorites = [.. storage.Load().Select(CreateTile)];
        Refresh();
    }

    /// <summary>Ocorre quando um app foi aberto.</summary>
    public event EventHandler? Opened;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWriting))]
    public partial string Query { get; set; } = "";

    /// <summary>Verdadeiro com algum texto no campo.</summary>
    public bool IsWriting => Query.Length > 0;

    /// <summary>Verdadeiro quando a grade mostra os apps instalados, para um deles virar favorito.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hint), nameof(Footer))]
    public partial bool IsAdding { get; private set; }

    /// <summary>Verdadeiro quando o painel mostra o que saiu de um pedido falado, no lugar dos favoritos.</summary>
    public bool IsAnswering => _answer.Length > 0;

    /// <summary>Verdadeiro com a janela de escolher arquivo aberta. Clicar nela não é clicar fora do Chico.</summary>
    public bool IsPickingFile { get; private set; }

    public string Hint => IsAdding ? "Qual app adicionar?" : "O que vamos abrir?";

    public string Footer => IsAnswering && _options.Count == 0
        ? "Esc fechar"
        : $"setas escolher · Enter {(IsAdding ? "adicionar" : "abrir")} · Esc {(IsAdding ? "voltar" : "fechar")}";

    /// <summary>Os quadros à vista, já divididos em linhas.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<IReadOnlyList<AppTileViewModel>> Rows { get; private set; } = [];

    /// <summary>A linha do quadro escolhido, para a tela rolar até ela. Menos um sem nada escolhido.</summary>
    [ObservableProperty]
    public partial int SelectedRow { get; private set; } = -1;

    /// <summary>O que há para explicar. Vazio quando não há nada.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = "";

    /// <summary>Verdadeiro sem nenhum favorito, quando a grade não teria o que mostrar.</summary>
    [ObservableProperty]
    public partial bool ShowsAddButton { get; private set; }

    private AppTileViewModel? Selected => _shown.Find(tile => tile.IsSelected);

    /// <summary>Mostra o que saiu de um pedido falado. Digitar ou fechar volta aos favoritos.</summary>
    public void ShowAnswer(VoiceAnswer answer)
    {
        Reset();
        _answer = answer.Message;
        _options = [.. answer.Apps.Select(CreateTile)];
        Refresh();
    }

    partial void OnQueryChanged(string value)
    {
        ClearAnswer();
        Refresh();
    }

    private void ClearAnswer()
    {
        _answer = "";
        _options = [];
    }

    /// <summary>Volta ao começo: os favoritos, sem texto. Vale ao fechar e ao desistir de adicionar.</summary>
    [RelayCommand]
    private void Reset()
    {
        IsAdding = false;
        _installed = [];
        ClearAnswer();
        Query = "";
        Refresh();
    }

    /// <summary>Anda na grade: 1 para o lado, ou uma linha inteira. Para nas pontas.</summary>
    [RelayCommand]
    private void Move(int offset)
    {
        if (Selected is not { } selected)
        {
            return;
        }

        int target = _shown.IndexOf(selected) + offset;

        if (target >= 0 && target < _shown.Count)
        {
            Select(_shown[target]);
        }
        else if (offset > 1 && SelectedRow < Rows.Count - 1)
        {
            // A última linha pode ser mais curta: descer leva ao fim dela.
            Select(_shown[^1]);
        }
    }

    [RelayCommand]
    private Task ActivateSelectedAsync()
    {
        if (ShowsAddButton)
        {
            StartAddingCommand.Execute(null);
            return Task.CompletedTask;
        }

        return Selected is { } selected ? ActivateAsync(selected) : Task.CompletedTask;
    }

    /// <summary>Abre o app ou, na escolha de um novo, o torna favorito.</summary>
    [RelayCommand]
    private async Task ActivateAsync(AppTileViewModel tile)
    {
        if (tile.App is not { } app)
        {
            StartAddingCommand.Execute(null);
        }
        else if (IsAdding)
        {
            AddFavorite(app);
        }
        else if (await _launcher.OpenAsync(app))
        {
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Message = IsAnswering
                ? $"Não consegui abrir {app.Name}."
                : $"Não consegui abrir {app.Name}. Se ele foi desinstalado, remova com o botão direito.";
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task StartAddingAsync()
    {
        IsAdding = true;
        _isLoading = true;
        Query = "";
        Refresh();

        IReadOnlyList<AppEntry> apps = await _catalog.ListAsync();
        _isLoading = false;

        // A pessoa pode ter voltado ou fechado enquanto a lista era lida.
        if (IsAdding)
        {
            _installed = [.. apps.Where(app => !IsFavorite(app)).Select(CreateTile)];
            Refresh();
        }
    }

    [RelayCommand]
    private void PickFile()
    {
        IsPickingFile = true;
        string? path = _filePicker.PickApp();
        IsPickingFile = false;

        if (path is not null)
        {
            AddFavorite(new AppEntry(Path.GetFileNameWithoutExtension(path), path));
        }
    }

    [RelayCommand]
    private void Remove(AppTileViewModel tile)
    {
        if (_favorites.Remove(tile))
        {
            SaveFavorites();
        }
    }

    private void AddFavorite(AppEntry app)
    {
        Reset();

        if (!IsFavorite(app))
        {
            _favorites.Add(CreateTile(app));
            SaveFavorites();
        }

        Select(_favorites.Find(tile => tile.App!.IsSameApp(app)));
    }

    private void SaveFavorites()
    {
        bool saved = _storage.Save([.. _favorites.Select(tile => tile.App!)]);
        Refresh();

        if (!saved)
        {
            Message = SaveFailedMessage;
        }
    }

    private bool IsFavorite(AppEntry app) => _favorites.Exists(tile => tile.App!.IsSameApp(app));

    private AppTileViewModel CreateTile(AppEntry app) => new(app, _icons);

    private void Refresh()
    {
        string query = Query.Trim();
        _shown = IsAnswering ? [.. _options] : Filter(IsAdding ? _installed : _favorites, query);
        ShowsAddButton = !IsAdding && !IsAnswering && _favorites.Count == 0;
        Message = ChooseMessage(query);

        if (!IsAdding && !IsAnswering && query.Length == 0 && _favorites.Count > 0)
        {
            _shown.Add(_addTile);
        }

        Rows = [.. _shown.Chunk(Columns)];
        OnPropertyChanged(nameof(Footer));
        Select(_shown.FirstOrDefault());
    }

    private string ChooseMessage(string query)
    {
        if (IsAnswering)
        {
            return _answer;
        }

        if (IsAdding && _isLoading)
        {
            return LoadingMessage;
        }

        if (IsAdding && _installed.Count == 0)
        {
            return NoAppsMessage;
        }

        if (_shown.Count > 0)
        {
            return "";
        }

        if (query.Length == 0)
        {
            return NoFavoritesMessage;
        }

        return IsAdding ? NoAppFoundMessage : NoFavoriteFoundMessage;
    }

    /// <summary>Os que têm o texto no nome. Os que começam com ele vêm primeiro, e o resto da ordem não muda.</summary>
    private static List<AppTileViewModel> Filter(List<AppTileViewModel> tiles, string query)
    {
        if (query.Length == 0)
        {
            return [.. tiles];
        }

        return [.. tiles
            .Select(tile => (Tile: tile, Position: FindIgnoringAccents(tile.Name, query)))
            .Where(match => match.Position >= 0)
            .OrderBy(match => match.Position > 0)
            .Select(match => match.Tile)];
    }

    private static int FindIgnoringAccents(string name, string query) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            name, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    private void Select(AppTileViewModel? tile)
    {
        // Todos, e não só os à vista: o escolhido antes pode ter saído do filtro.
        foreach (AppTileViewModel other in _favorites.Concat(_installed).Concat(_options).Append(_addTile))
        {
            other.IsSelected = other == tile;
        }

        SelectedRow = tile is null ? -1 : _shown.IndexOf(tile) / Columns;
    }
}
