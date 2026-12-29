namespace ChicoAI.App.Models;

/// <summary>Quanto uma função, como a tradução, gastou com IA no mês. O valor é em dólar.</summary>
/// <param name="Feature">O nome que a ChicoAPI dá à função, como "translation".</param>
public sealed record FeatureSpending(string Feature, int Calls, decimal Cost);
