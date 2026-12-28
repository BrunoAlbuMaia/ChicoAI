using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Guarda as configurações em uso, salva cada mudança e avisa quem depende delas.</summary>
public sealed class SettingsManager(ISettingsStorage storage) : ISettingsManager
{
    public event EventHandler? Changed;

    public AppSettings Current { get; private set; } = storage.Load();

    public bool SaveFailed { get; private set; }

    public void Change(AppSettings updated)
    {
        // Um record compara pelo conteúdo: sem mudança de verdade, nada é gravado no disco.
        if (updated == Current)
        {
            return;
        }

        Current = updated;
        SaveFailed = !storage.Save(updated);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
