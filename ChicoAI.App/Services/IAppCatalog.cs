using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Sabe quais apps estão instalados.</summary>
public interface IAppCatalog
{
    /// <summary>Lista os apps instalados, em ordem alfabética. Devolve uma lista vazia se não for possível ler.</summary>
    Task<IReadOnlyList<AppEntry>> ListAsync();
}
