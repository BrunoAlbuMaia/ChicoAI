namespace ChicoAI.App.Models;

/// <summary>Quanto a chave de IA gastou no mês e o limite dela. Os valores são em dólar.</summary>
public sealed record AiSpending(DateOnly FirstDay, DateOnly LastDay, decimal Cost, decimal Limit, decimal Remaining)
{
    // Os limites da ChicoAPI.
    public const decimal MinLimit = 0.01m;
    public const decimal MaxLimit = 1000m;
    private const int LimitDecimalPlaces = 2;

    /// <summary>Verdadeiro quando a IA parou até o mês virar ou o limite aumentar.</summary>
    public bool IsLimitReached { get; init; }

    /// <summary>Quantos usos podem ter custado algo que a ChicoAPI não soube calcular.</summary>
    public int CallsWithoutCost { get; init; }

    public IReadOnlyList<FeatureSpending> Features { get; init; } = [];

    /// <summary>A mesma regra da ChicoAPI para o limite do mês.</summary>
    public static bool IsValidLimit(decimal limit) =>
        limit is >= MinLimit and <= MaxLimit && limit.Scale <= LimitDecimalPlaces;
}
