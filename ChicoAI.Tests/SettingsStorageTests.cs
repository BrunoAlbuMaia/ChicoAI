using System.IO;
using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class SettingsStorageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ChicoAI.Tests", Guid.NewGuid().ToString("N"));

    private readonly FakeSecretProtector _protector = new();

    private string FilePath => Path.Combine(_folder, "configuracoes.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var storage = new SettingsStorage(FilePath, _protector);

        Assert.Equal(new AppSettings(), storage.Load());
    }

    [Fact]
    public void Load_FileFromBeforeRename_KeepsChoices()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, """
            {
              "MinutosAteDormir": 1,
              "Piscar": false,
              "SeguirMouse": false,
              "Tamanho": "Pequeno",
              "DistanciaDoTopo": 0,
              "PodeArrastar": false,
              "SempreNoTopo": false
            }
            """);

        var expected = new AppSettings
        {
            SleepAfterMinutes = 1,
            Blink = false,
            FollowMouse = false,
            Size = ChicoSize.Small,
            TopOffset = 0,
            CanDrag = false,
            AlwaysOnTop = false
        };

        Assert.Equal(expected, new SettingsStorage(FilePath, _protector).Load());
    }

    [Fact]
    public void SaveAndLoad_KeepsChoices()
    {
        var storage = new SettingsStorage(FilePath, _protector);
        var chosen = new AppSettings
        {
            SleepAfterMinutes = 5,
            Blink = false,
            FollowMouse = false,
            Size = ChicoSize.Large,
            TopOffset = 24,
            CanDrag = false,
            AlwaysOnTop = false,
            ReminderSound = false,
            ApiAddress = "https://api.exemplo.com",
            ApiToken = "token-de-teste",
            AiKey = "chave-de-teste",
            AiModel = "outro-modelo"
        };

        Assert.True(storage.Save(chosen));
        Assert.Equal(chosen, storage.Load());
    }

    [Fact]
    public void Save_WritesTheSecretsProtected()
    {
        var storage = new SettingsStorage(FilePath, new WindowsSecretProtector());

        Assert.True(storage.Save(new AppSettings { ApiToken = "token-de-teste", AiKey = "chave-de-teste" }));

        Assert.DoesNotContain("-de-teste", File.ReadAllText(FilePath));
        Assert.Equal(("token-de-teste", "chave-de-teste"), (storage.Load().ApiToken, storage.Load().AiKey));
    }

    [Fact]
    public void Save_WhenTheTokenCannotBeProtected_WritesNothing()
    {
        _protector.Fails = true;
        var storage = new SettingsStorage(FilePath, _protector);

        Assert.False(storage.Save(new AppSettings { ApiToken = "token-de-teste" }));
        Assert.False(File.Exists(FilePath));
    }

    [Theory]
    [InlineData("null", "null")]
    [InlineData("\"http://api.exemplo.com\"", "\"token sem proteção\"")]
    public void Load_BadConnection_ReturnsToDefaults(string address, string token)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, $$"""{ "EnderecoDaApi": {{address}}, "TokenDaApi": {{token}}, "ChaveDaIa": {{token}}, "ModeloDaIa": {{token}} }""");

        AppSettings loaded = new SettingsStorage(FilePath, _protector).Load();

        Assert.Equal(new AppSettings(), loaded);
    }

    [Fact]
    public void Save_CreatesFolder_WhenMissing()
    {
        var storage = new SettingsStorage(FilePath, _protector);

        Assert.True(storage.Save(new AppSettings()));
        Assert.True(File.Exists(FilePath));
    }

    [Fact]
    public void Load_CorruptedFile_ReturnsDefaults()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, "{ isto não é json");
        var storage = new SettingsStorage(FilePath, _protector);

        Assert.Equal(new AppSettings(), storage.Load());
    }

    [Fact]
    public void Load_OutOfRangeValues_SanitizesThem()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(
            FilePath,
            """
            {
              "MinutosAteDormir": 999,
              "Piscar": false,
              "SeguirMouse": false,
              "Tamanho": 99,
              "DistanciaDoTopo": 999,
              "PodeArrastar": false,
              "SempreNoTopo": false
            }
            """);
        var storage = new SettingsStorage(FilePath, _protector);

        AppSettings loaded = storage.Load();

        Assert.Equal(240, loaded.SleepAfterMinutes);
        Assert.Equal(ChicoSize.Medium, loaded.Size);
        Assert.Equal(200, loaded.TopOffset);
        Assert.False(loaded.Blink);
        Assert.False(loaded.AlwaysOnTop);
    }

    [Fact]
    public void Save_ReturnsFalse_WhenItCannotWrite()
    {
        // Uma pasta com o mesmo nome do arquivo faz a troca falhar.
        Directory.CreateDirectory(FilePath);
        var storage = new SettingsStorage(FilePath, _protector);

        Assert.False(storage.Save(new AppSettings()));
    }
}
