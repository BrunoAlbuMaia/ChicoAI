namespace ChicoAI.App.Models;

/// <summary>Por que a IA não traduziu. Nesses casos, a ChicoAPI traduz sem ela.</summary>
public enum AiProblem
{
    KeyRefused,
    NoCredit,
    ModelNotFound,
    RateLimited,
    LimitReached,
    UsageUnavailable,
    Unavailable
}
