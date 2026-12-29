using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Dá o ícone de um app, grande o bastante para telas de alta resolução.</summary>
public interface IAppIcons
{
    /// <summary>O ícone em PNG, ou nulo se não for possível ler.</summary>
    Task<byte[]?> GetAsync(AppEntry app);
}
