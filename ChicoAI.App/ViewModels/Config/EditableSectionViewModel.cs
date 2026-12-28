using ChicoAI.App.Models;
using ChicoAI.App.Services;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Uma seção que altera as configurações e acompanha as mudanças feitas em outro lugar.</summary>
public abstract class EditableSectionViewModel : SectionViewModel, IDisposable
{
    private readonly ISettingsManager _settingsManager;

    protected EditableSectionViewModel(ISettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
        _settingsManager.Changed += OnSettingsChanged;
    }

    protected AppSettings Current => _settingsManager.Current;

    public void Dispose() => _settingsManager.Changed -= OnSettingsChanged;

    protected void Change(AppSettings updated) => _settingsManager.Change(updated);

    // Nome vazio avisa a tela que todas as propriedades podem ter mudado.
    private void OnSettingsChanged(object? sender, EventArgs e) => OnPropertyChanged(string.Empty);
}
