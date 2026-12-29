using System.Text.Json.Serialization;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os apps favoritos em um arquivo JSON.</summary>
public sealed class FavoritesStorage(string filePath) : IFavoritesStorage
{
    private readonly JsonListFile<SavedFavorite> _file = new(filePath);

    // O arquivo pode ter sido editado à mão.
    public IReadOnlyList<AppEntry> Load() =>
    [
        .. _file.Load()
            .Where(favorite => !string.IsNullOrWhiteSpace(favorite.Name) && !string.IsNullOrWhiteSpace(favorite.Target))
            .DistinctBy(favorite => favorite.Target, StringComparer.OrdinalIgnoreCase)
            .Select(favorite => new AppEntry(favorite.Name!, favorite.Target!))
    ];

    public bool Save(IReadOnlyCollection<AppEntry> favorites) =>
        _file.Save(favorites.Select(favorite => new SavedFavorite(favorite.Name, favorite.Target)));

    /// <summary>O favorito como fica no arquivo.</summary>
    private sealed record SavedFavorite(
        [property: JsonPropertyName("Nome")] string? Name,
        [property: JsonPropertyName("Endereco")] string? Target);
}
