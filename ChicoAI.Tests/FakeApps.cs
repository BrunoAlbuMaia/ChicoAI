using ChicoAI.App.Models;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

/// <summary>Um computador de mentira, com tudo o que a busca rápida pede.</summary>
internal sealed class FakeApps : IFavoritesStorage, IAppCatalog, IAppLauncher, IAppIcons, IFilePicker
{
    public IReadOnlyList<AppEntry> Saved { get; set; } = [];

    public bool SaveFails { get; set; }

    public TaskCompletionSource<IReadOnlyList<AppEntry>> Installed { get; set; } = new();

    public List<AppEntry> Opened { get; } = [];

    public bool OpenFails { get; set; }

    public List<AppEntry> IconRequests { get; } = [];

    public Func<string?> Pick { get; set; } = () => null;

    public static AppEntry App(string name) => new(name, $@"shell:AppsFolder\{name}");

    public SearchViewModel CreateSearch() => new(this, this, this, this, this);

    public IReadOnlyList<AppEntry> Load() => Saved;

    public bool Save(IReadOnlyCollection<AppEntry> favorites)
    {
        if (!SaveFails)
        {
            Saved = [.. favorites];
        }

        return !SaveFails;
    }

    public Task<IReadOnlyList<AppEntry>> ListAsync() => Installed.Task;

    public Task<bool> OpenAsync(AppEntry app)
    {
        Opened.Add(app);
        return Task.FromResult(!OpenFails);
    }

    public Task<byte[]?> GetAsync(AppEntry app)
    {
        IconRequests.Add(app);
        return Task.FromResult<byte[]?>([1]);
    }

    public string? PickApp() => Pick();
}
