using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>A lista de seções das configurações e qual delas está aberta.</summary>
public sealed partial class ConfigViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsManager _settingsManager;

    public ConfigViewModel(IEnumerable<SectionViewModel> sections, ISettingsManager settingsManager)
    {
        Sections = [.. sections];

        if (Sections.Count == 0)
        {
            throw new InvalidOperationException("É preciso registrar ao menos uma seção de configurações.");
        }

        SelectedSection = Sections[0];
        _settingsManager = settingsManager;
        _settingsManager.Changed += OnSettingsChanged;
    }

    /// <summary>Na ordem em que foram registradas no App.</summary>
    public IReadOnlyList<SectionViewModel> Sections { get; }

    [ObservableProperty]
    public partial SectionViewModel SelectedSection { get; set; }

    [ObservableProperty]
    public partial bool SaveFailed { get; private set; }

    public void SelectFirst() => SelectedSection = Sections[0];

    public void Dispose() => _settingsManager.Changed -= OnSettingsChanged;

    private void OnSettingsChanged(object? sender, EventArgs e) =>
        SaveFailed = _settingsManager.SaveFailed;
}
