using System.Text.Json.Serialization;

namespace ChicoAI.App.Models;

/// <summary>Os tamanhos que a pílula pode ter.</summary>
public enum ChicoSize
{
    [JsonStringEnumMemberName("Pequeno")]
    Small,

    [JsonStringEnumMemberName("Medio")]
    Medium,

    [JsonStringEnumMemberName("Grande")]
    Large
}
