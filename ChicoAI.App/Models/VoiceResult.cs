namespace ChicoAI.App.Models;

/// <summary>O resultado de ouvir uma frase.</summary>
/// <param name="Outcome">No que deu.</param>
/// <param name="Heard">A frase, como foi entendida. Vazia se nada foi ouvido.</param>
/// <param name="Apps">Os apps que combinam, do mais parecido ao menos parecido.</param>
public sealed record VoiceResult(VoiceOutcome Outcome, string Heard, IReadOnlyList<AppEntry> Apps);
