using ChicoAI.App.Models;
using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

public sealed class SearchViewModelTests
{
    private readonly FakeApps _apps = new();

    [Theory]
    [InlineData("calc", "Calculadora")]
    [InlineData("CALC", "Calculadora")]
    [InlineData("musica", "Música")]
    [InlineData("MÚS", "Música")]
    [InlineData(" word ", "Word")]
    public void Query_IgnoresCaseAndAccents(string query, string expected)
    {
        SearchViewModel search = Create("Calculadora", "Música", "Word");

        search.Query = query;

        Assert.Equal([expected], Names(search));
    }

    [Fact]
    public void Query_ShowsFirstTheNamesThatStartWithIt()
    {
        SearchViewModel search = Create("Visual Studio Code", "Bloco", "Code", "Codex");

        search.Query = "code";

        Assert.Equal(["Code", "Codex", "Visual Studio Code"], Names(search));
        Assert.Equal("Code", SelectedName(search));
    }

    [Fact]
    public void Query_WithNoMatch_Explains()
    {
        SearchViewModel search = Create("Word");

        search.Query = "xyz";

        Assert.Empty(search.Rows);
        Assert.Equal("Nenhum app favorito com esse nome", search.Message);
        Assert.False(search.ShowsAddButton);
    }

    [Fact]
    public void AddTile_IsTheLast_OnlyWithoutText()
    {
        SearchViewModel search = Create("Word");
        Assert.Equal(["Word", "Adicionar"], Names(search));

        search.Query = "adicionar";
        Assert.Empty(search.Rows);
    }

    [Fact]
    public void Move_WalksTheGrid_AndStopsAtTheEdges()
    {
        // Duas linhas: A B C D / E F Adicionar.
        SearchViewModel search = Create("A", "B", "C", "D", "E", "F");
        Assert.Equal("A", SelectedName(search));

        AssertMove(search, -1, "A");
        AssertMove(search, 1, "B");
        AssertMove(search, SearchViewModel.Columns, "F");
        Assert.Equal(1, search.SelectedRow);
        AssertMove(search, SearchViewModel.Columns, "F");
        AssertMove(search, -SearchViewModel.Columns, "B");
        AssertMove(search, 1, "C");
        AssertMove(search, 1, "D");
        AssertMove(search, SearchViewModel.Columns, "Adicionar");
        AssertMove(search, 1, "Adicionar");
    }

    [Fact]
    public async Task Enter_OpensTheSelected()
    {
        SearchViewModel search = Create("Word", "Excel");
        bool opened = false;
        search.Opened += (_, _) => opened = true;
        search.MoveCommand.Execute(1);

        await search.ActivateSelectedCommand.ExecuteAsync(null);

        Assert.Equal([FakeApps.App("Excel")], _apps.Opened);
        Assert.True(opened);
    }

    [Fact]
    public async Task OpenFailure_ExplainsAndStaysOpen()
    {
        SearchViewModel search = Create("Word");
        bool opened = false;
        search.Opened += (_, _) => opened = true;
        _apps.OpenFails = true;

        await search.ActivateSelectedCommand.ExecuteAsync(null);

        Assert.False(opened);
        Assert.Contains("Word", search.Message);
        Assert.Equal(["Word", "Adicionar"], Names(search));
    }

    [Fact]
    public async Task WithoutFavorites_EnterStartsAdding_AndTheChosenAppIsSaved()
    {
        SearchViewModel search = Create();
        Assert.True(search.ShowsAddButton);
        Assert.Empty(search.Rows);

        await search.ActivateSelectedCommand.ExecuteAsync(null);
        Assert.True(search.IsAdding);
        Assert.Equal("Procurando os apps...", search.Message);

        await FinishListing(search, "Excel", "Word");
        Assert.Equal(["Excel", "Word"], Names(search));
        Assert.Empty(search.Message);

        search.Query = "wo";
        await search.ActivateSelectedCommand.ExecuteAsync(null);

        Assert.False(search.IsAdding);
        Assert.Empty(search.Query);
        Assert.Equal([FakeApps.App("Word")], _apps.Saved);
        Assert.Equal("Word", SelectedName(search));
        Assert.Empty(_apps.Opened);
    }

    [Fact]
    public async Task Adding_HidesWhatIsAlreadyAFavorite()
    {
        SearchViewModel search = Create("Word");
        search.StartAddingCommand.Execute(null);

        await FinishListing(search, "WORD", "Excel");

        Assert.Equal(["Excel"], Names(search));
    }

    [Fact]
    public async Task Reset_BeforeTheListArrives_KeepsTheFavorites()
    {
        SearchViewModel search = Create("Word");
        search.StartAddingCommand.Execute(null);

        search.ResetCommand.Execute(null);
        await FinishListing(search, "Excel");

        Assert.False(search.IsAdding);
        Assert.Equal(["Word", "Adicionar"], Names(search));
    }

    [Fact]
    public async Task Adding_WhenNothingCanBeListed_PointsToTheFile()
    {
        SearchViewModel search = Create("Word");
        search.StartAddingCommand.Execute(null);

        await FinishListing(search);

        Assert.Contains("Escolher arquivo", search.Message);
    }

    [Fact]
    public void PickFile_AddsItOnce_AndIsNotAClickOutside()
    {
        SearchViewModel search = Create();
        bool wasPicking = false;
        _apps.Pick = () =>
        {
            wasPicking = search.IsPickingFile;
            return @"C:\Jogos\Meu Jogo.exe";
        };

        search.PickFileCommand.Execute(null);
        _apps.Pick = () => @"c:\jogos\MEU JOGO.exe";
        search.PickFileCommand.Execute(null);

        Assert.True(wasPicking);
        Assert.False(search.IsPickingFile);
        Assert.Equal([new AppEntry("Meu Jogo", @"C:\Jogos\Meu Jogo.exe")], _apps.Saved);
    }

    [Fact]
    public void Remove_SavesWithoutIt()
    {
        SearchViewModel search = Create("Word", "Excel");

        search.RemoveCommand.Execute(search.Rows[0][0]);

        Assert.Equal([FakeApps.App("Excel")], _apps.Saved);
        Assert.Equal("Excel", SelectedName(search));
    }

    [Fact]
    public void SaveFailure_IsExplained()
    {
        SearchViewModel search = Create("Word", "Excel");
        _apps.SaveFails = true;

        search.RemoveCommand.Execute(search.Rows[0][0]);

        Assert.Contains("gravar", search.Message);
        Assert.Equal(["Excel", "Adicionar"], Names(search));
    }

    [Fact]
    public void Icon_IsRequestedOnlyWhenShown_AndOnlyOnce()
    {
        SearchViewModel search = Create("Word", "Excel");
        Assert.Empty(_apps.IconRequests);

        AppTileViewModel tile = search.Rows[0][0];
        _ = tile.Icon;

        Assert.NotNull(tile.Icon);
        Assert.Equal([FakeApps.App("Word")], _apps.IconRequests);
    }

    private static void AssertMove(SearchViewModel search, int offset, string expected)
    {
        search.MoveCommand.Execute(offset);
        Assert.Equal(expected, SelectedName(search));
    }

    private static IEnumerable<string> Names(SearchViewModel search) =>
        search.Rows.SelectMany(row => row).Select(tile => tile.Name);

    private static string SelectedName(SearchViewModel search) =>
        search.Rows.SelectMany(row => row).Single(tile => tile.IsSelected).Name;

    private SearchViewModel Create(params string[] favorites)
    {
        _apps.Saved = [.. favorites.Select(FakeApps.App)];
        return _apps.CreateSearch();
    }

    private async Task FinishListing(SearchViewModel search, params string[] names)
    {
        Task listing = search.StartAddingCommand.ExecutionTask!;
        _apps.Installed.SetResult([.. names.Select(FakeApps.App)]);
        await listing;
    }
}
