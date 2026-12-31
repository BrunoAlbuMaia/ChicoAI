namespace ChicoAI.App.Models;

/// <summary>No que deu ouvir uma frase.</summary>
public enum VoiceOutcome
{
    /// <summary>Pediu um app, e o primeiro da lista é ele.</summary>
    Certain,

    /// <summary>Pediu um app, mas só a pessoa pode dizer qual. A lista pode estar vazia.</summary>
    Unsure,

    /// <summary>Falou outra coisa.</summary>
    NotARequest,

    /// <summary>Não falou, ou não deu para entender.</summary>
    NothingHeard,

    /// <summary>Não há microfone, ou o Windows não deixa usá-lo.</summary>
    NoMicrophone,

    /// <summary>O reconhecimento de voz não funciona neste computador.</summary>
    Unavailable
}
