using ChicoAI.App.Models;

namespace ChicoAI.App.ViewModels;

/// <summary>O que dizer quando a IA não traduziu. O tradutor e a seção Conexão usam as mesmas palavras.</summary>
public static class AiProblemText
{
    public static string For(AiProblem problem) => problem switch
    {
        AiProblem.KeyRefused => "chave recusada",
        AiProblem.NoCredit => "conta sem crédito",
        AiProblem.ModelNotFound => "modelo não encontrado",
        AiProblem.RateLimited => "muitos pedidos seguidos",
        AiProblem.LimitReached => "limite do mês atingido",
        AiProblem.UsageUnavailable => "não deu para conferir o limite",
        _ => "não respondeu"
    };
}
