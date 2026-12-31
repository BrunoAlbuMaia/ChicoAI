using ChicoAI.App.Models;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Todos os atalhos do Chico. A janela os registra a partir daqui, e a tela mostra os mesmos.</summary>
public sealed class ShortcutsSectionViewModel : SectionViewModel
{
    public ShortcutsSectionViewModel()
    {
        Everywhere = [Voice, Search, ToEnglish, ToPortuguese, Translator, Reminder, Chat, Config];
        WhenFocused = [Back];
    }

    public override string Title => "Atalhos";

    public override string Icon => "\uE765";

    public ShortcutViewModel Voice { get; } = new(new Shortcut(
        "Abrir um app falando", "Aperte e diga, por exemplo, “Abre a calculadora”. O microfone fecha quando você para de falar.", "Alt", "V"));

    public ShortcutViewModel Search { get; } = new(new Shortcut(
        "Abrir um app favorito", "Abre a busca. Digite algumas letras do app e aperte Enter.", "Alt", "B"));

    public ShortcutViewModel ToEnglish { get; } = new(new Shortcut(
        "Trocar a seleção pelo inglês", "Selecione o que você escreveu, em qualquer programa, e aperte. Confira o texto antes de enviar.", "Alt", "E"));

    public ShortcutViewModel ToPortuguese { get; } = new(new Shortcut(
        "Ver a seleção em português", "Selecione um texto em inglês, em qualquer programa, e aperte. A tradução aparece no Chico.", "Alt", "P"));

    public ShortcutViewModel Translator { get; } = new(new Shortcut(
        "Abrir o tradutor", "Traduz o que você escrever, entre inglês e português. Aperte de novo para fechar.", "Alt", "T"));

    public ShortcutViewModel Reminder { get; } = new(new Shortcut(
        "Criar ou ver lembretes", "Abre os lembretes, para criar um novo ou apagar os que esperam a hora.", "Alt", "L"));

    public ShortcutViewModel Chat { get; } = new(new Shortcut(
        "Conversar", "Abre o chat. As respostas ainda são de exemplo.", "Alt", "C"));

    public ShortcutViewModel Config { get; } = new(new Shortcut(
        "Abrir as configurações", "Abre esta tela. Aperte de novo para fechar.", "Alt", "S"));

    public ShortcutViewModel Back { get; } = new(new Shortcut(
        "Voltar ou fechar", "Fecha o que estiver aberto no Chico. Ao adicionar um app, volta aos favoritos.", "None", "Escape"));

    /// <summary>Os que funcionam com qualquer programa na frente.</summary>
    public IReadOnlyList<ShortcutViewModel> Everywhere { get; }

    /// <summary>Os que só funcionam depois de clicar no Chico.</summary>
    public IReadOnlyList<ShortcutViewModel> WhenFocused { get; }
}
