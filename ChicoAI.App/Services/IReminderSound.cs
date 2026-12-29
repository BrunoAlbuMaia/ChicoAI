namespace ChicoAI.App.Services;

/// <summary>Toca o aviso de um lembrete.</summary>
public interface IReminderSound
{
    /// <summary>Toca uma vez, sem esperar terminar. Tocar de novo recomeça.</summary>
    void Play();
}
