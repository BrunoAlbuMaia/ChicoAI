using ChicoAI.App.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Uma linha da lista de atalhos.</summary>
public sealed partial class ShortcutViewModel(Shortcut shortcut) : ObservableObject
{
    private const string NoModifier = "None";

    public Shortcut Shortcut { get; } = shortcut;

    /// <summary>As teclas, com o nome escrito no teclado.</summary>
    public IReadOnlyList<string> Keys { get; } = shortcut.Modifier == NoModifier
        ? [NameOf(shortcut.Key)]
        : [NameOf(shortcut.Modifier), NameOf(shortcut.Key)];

    /// <summary>Verdadeiro se outro programa já usa estas teclas. Aí elas só funcionam com o Chico em foco.</summary>
    [ObservableProperty]
    public partial bool IsTaken { get; set; }

    private static string NameOf(string key) => key is "Escape" ? "Esc" : key;
}
