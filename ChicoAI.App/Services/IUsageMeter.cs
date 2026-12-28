using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Mede quanto o próprio Chico gasta do computador.</summary>
public interface IUsageMeter
{
    /// <summary>Mede agora. O processador é a média desde a chamada anterior.</summary>
    ChicoUsage Measure();
}
