namespace ChicoAI.App.Services;

/// <summary>Percebe quando a hora do computador pode ter pulado, o que engana quem está esperando.</summary>
public interface IClockWatcher
{
    /// <summary>Ocorre ao voltar da suspensão e quando a hora do computador é mudada.</summary>
    event EventHandler? Jumped;
}
