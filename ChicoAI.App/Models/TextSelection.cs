namespace ChicoAI.App.Models;

/// <summary>Um texto selecionado em outro programa.</summary>
/// <param name="Text">O texto, como estava.</param>
/// <param name="Window">O número que o Windows deu à janela dele.</param>
public sealed record TextSelection(string Text, nint Window);
