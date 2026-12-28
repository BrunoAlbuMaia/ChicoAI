using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>O lugar único das configurações em uso.</summary>
public interface ISettingsManager
{
    /// <summary>Ocorre depois de cada mudança de verdade, já com o resultado do salvamento.</summary>
    event EventHandler? Changed;

    AppSettings Current { get; }

    /// <summary>Verdadeiro se a última mudança não pôde ser salva. Ela continua valendo até o Chico fechar.</summary>
    bool SaveFailed { get; }

    /// <summary>Aplica e salva. Não faz nada se as novas forem iguais às atuais.</summary>
    void Change(AppSettings updated);
}
