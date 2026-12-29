using ChicoAI.App.Services;

namespace ChicoAI.Tests;

/// <summary>Guarda o que foi copiado, sem mexer na área de transferência de verdade.</summary>
internal sealed class FakeClipboard : IClipboard
{
    public string? Text { get; private set; }

    public bool IsBusy { get; set; }

    public bool TryCopy(string text)
    {
        if (!IsBusy)
        {
            Text = text;
        }

        return !IsBusy;
    }
}
