using ChicoAI.App.Models;

namespace ChicoAI.App.ViewModels;

/// <summary>O que dizer quando um pedido falado não abriu um app.</summary>
public static class VoiceAnswerText
{
    public static string For(VoiceResult result) => result.Outcome switch
    {
        VoiceOutcome.Certain => $"Não consegui abrir {result.Apps[0].Name}.",
        VoiceOutcome.Unsure when result.Apps.Count > 0 => $"Ouvi “{result.Heard}” Qual destes?",
        VoiceOutcome.Unsure => $"Ouvi “{result.Heard}” Não achei esse app.",
        VoiceOutcome.NotARequest => $"Ouvi “{result.Heard}” Por enquanto só sei abrir apps, como em “Abre a calculadora”.",
        VoiceOutcome.NothingHeard => "Não ouvi nada. Aperte Alt+V e fale de novo.",
        VoiceOutcome.NoMicrophone =>
            "Não consegui usar o microfone. Veja se ele está ligado e se o Windows deixa os aplicativos usá-lo, "
            + "em Configurações, Privacidade e segurança, Microfone.",
        _ => "A voz não abriu neste computador. Instalar o Chico de novo pode resolver."
    };
}
