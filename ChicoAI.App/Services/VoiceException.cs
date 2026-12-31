namespace ChicoAI.App.Services;

/// <summary>Não foi possível ouvir a pessoa.</summary>
public sealed class VoiceException(bool isMicrophone, string message, Exception? cause = null) : Exception(message, cause)
{
    /// <summary>Verdadeiro se o problema é o microfone, e não o reconhecimento de voz.</summary>
    public bool IsMicrophone { get; } = isMicrophone;
}
