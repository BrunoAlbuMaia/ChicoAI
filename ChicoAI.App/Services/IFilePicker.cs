namespace ChicoAI.App.Services;

/// <summary>Pede à pessoa que escolha um arquivo.</summary>
public interface IFilePicker
{
    /// <summary>Espera a escolha de um programa ou atalho.</summary>
    /// <returns>O caminho completo, ou nulo se a pessoa desistiu.</returns>
    string? PickApp();
}
