using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda os apps favoritos entre uma abertura e outra do Chico.</summary>
public interface IFavoritesStorage
{
    /// <summary>Lê os favoritos, na ordem em que foram gravados. Devolve uma lista vazia se não houver ou se não for possível ler.</summary>
    IReadOnlyList<AppEntry> Load();

    /// <summary>Grava a lista no lugar da anterior.</summary>
    /// <returns>Falso se não foi possível gravar.</returns>
    bool Save(IReadOnlyCollection<AppEntry> favorites);
}
