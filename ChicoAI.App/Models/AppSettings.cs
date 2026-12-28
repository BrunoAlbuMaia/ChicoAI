using System.Text.Json.Serialization;

namespace ChicoAI.App.Models;

/// <summary>As escolhas do usuário. Os valores iniciais são o padrão do Chico.</summary>
/// <remarks>No arquivo, os nomes continuam em português, para não perder o que já foi salvo.</remarks>
public sealed record AppSettings
{
    /// <summary>Zero quer dizer nunca.</summary>
    [JsonPropertyName("MinutosAteDormir")]
    public int SleepAfterMinutes { get; init; } = 2;

    [JsonPropertyName("Piscar")]
    public bool Blink { get; init; } = true;

    [JsonPropertyName("SeguirMouse")]
    public bool FollowMouse { get; init; } = true;

    [JsonPropertyName("Tamanho")]
    public ChicoSize Size { get; init; } = ChicoSize.Medium;

    [JsonPropertyName("DistanciaDoTopo")]
    public double TopOffset { get; init; } = 8;

    [JsonPropertyName("PodeArrastar")]
    public bool CanDrag { get; init; } = true;

    [JsonPropertyName("SempreNoTopo")]
    public bool AlwaysOnTop { get; init; } = true;
}
