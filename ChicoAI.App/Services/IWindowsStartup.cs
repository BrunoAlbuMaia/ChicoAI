namespace ChicoAI.App.Services;

/// <summary>Liga e desliga a abertura do Chico junto com o Windows.</summary>
public interface IWindowsStartup
{
    /// <summary>Lido do Windows a cada vez, porque o usuário também pode mudar pelo Gerenciador de Tarefas.</summary>
    bool IsEnabled { get; }

    /// <summary>Devolve falso se o Windows não permitir a mudança.</summary>
    bool SetEnabled(bool enabled);
}
