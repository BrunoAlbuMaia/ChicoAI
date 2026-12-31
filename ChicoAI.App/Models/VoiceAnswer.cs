namespace ChicoAI.App.Models;

/// <summary>O que o Chico mostra quando ouviu a pessoa, mas não abriu nada.</summary>
/// <param name="Message">A explicação.</param>
/// <param name="Apps">As opções para escolher. Pode estar vazia.</param>
public sealed record VoiceAnswer(string Message, IReadOnlyList<AppEntry> Apps);
