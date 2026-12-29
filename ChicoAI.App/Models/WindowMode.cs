namespace ChicoAI.App.Models;

/// <summary>Quanto da tela o Chico ocupa agora.</summary>
public enum WindowMode
{
    /// <summary>Só a pílula com os olhos.</summary>
    Pill,

    /// <summary>A pílula esticada, com os botões em volta dos olhos.</summary>
    Open,

    /// <summary>O painel pequeno de conversa.</summary>
    Chat,

    /// <summary>O painel pequeno do tradutor.</summary>
    Translator,

    /// <summary>O painel pequeno de criar um lembrete.</summary>
    Reminder,

    /// <summary>O painel pequeno que avisa a hora de um lembrete.</summary>
    Alert,

    /// <summary>O painel de abrir um app favorito.</summary>
    Search,

    /// <summary>O painel grande de configurações.</summary>
    Config
}
