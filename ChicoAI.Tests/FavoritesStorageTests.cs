using System.IO;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class FavoritesStorageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ChicoAI.Tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "favoritos.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoad_KeepsFavoritesInOrder()
    {
        AppEntry[] favorites = [new("Word", @"C:\Word.exe"), new("Música", @"shell:AppsFolder\Musica!App")];

        Assert.True(new FavoritesStorage(FilePath).Save(favorites));

        Assert.Equal(favorites, new FavoritesStorage(FilePath).Load());
    }

    [Fact]
    public void Load_SkipsBrokenAndRepeatedEntries()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, """
            [null, {"Nome": "Sem endereço"}, {"Nome": "A", "Endereco": "C:/a.exe"}, {"Nome": "A de novo", "Endereco": "c:/A.EXE"}]
            """);

        Assert.Equal([new AppEntry("A", "C:/a.exe")], new FavoritesStorage(FilePath).Load());
    }
}
