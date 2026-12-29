using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Abre um app.</summary>
public interface IAppLauncher
{
    /// <summary>Pede ao Windows para abrir o app, sem esperar ele ficar pronto.</summary>
    /// <returns>Falso se ele não existe mais ou não pôde ser aberto.</returns>
    Task<bool> OpenAsync(AppEntry app);
}
