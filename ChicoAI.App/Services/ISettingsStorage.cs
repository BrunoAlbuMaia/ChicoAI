using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda as configurações entre uma abertura e outra do Chico.</summary>
public interface ISettingsStorage
{
    /// <summary>Lê o que foi salvo. Devolve o padrão se nada foi salvo ou se não for possível ler.</summary>
    AppSettings Load();

    /// <summary>Salva as configurações.</summary>
    /// <returns>Falso se não foi possível salvar.</returns>
    bool Save(AppSettings settings);
}
