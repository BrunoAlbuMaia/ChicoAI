namespace ChicoAI.App.Services;

/// <summary>A área de transferência, para levar um texto a outro programa.</summary>
public interface IClipboard
{
    /// <summary>Copia o texto. Devolve falso se outro programa estiver usando a área de transferência.</summary>
    bool TryCopy(string text);
}
