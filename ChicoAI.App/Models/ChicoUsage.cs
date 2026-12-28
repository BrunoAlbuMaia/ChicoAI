namespace ChicoAI.App.Models;

/// <summary>Quanto o Chico está gastando em um dado momento.</summary>
/// <param name="ProcessorPercent">Média do processador inteiro desde a medição anterior.</param>
public readonly record struct ChicoUsage(
    double MemoryInMegabytes,
    double ProcessorPercent,
    TimeSpan Uptime);
