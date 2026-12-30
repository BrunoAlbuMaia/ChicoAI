using System.Windows.Input;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.Tests;

public sealed class ShortcutsSectionViewModelTests
{
    private readonly ShortcutsSectionViewModel _section = new();

    private IEnumerable<ShortcutViewModel> All => _section.Everywhere.Concat(_section.WhenFocused);

    [Fact]
    public void Keys_UseTheNamesOnTheKeyboard()
    {
        Assert.Equal(["Alt", "B"], _section.Search.Keys);
        Assert.Equal(["Esc"], _section.Back.Keys);
    }

    [Fact]
    public void EveryShortcut_HasKeysThatWindowsKnows()
    {
        Assert.All(All, item =>
        {
            Assert.True(Enum.TryParse<ModifierKeys>(item.Shortcut.Modifier, out _));
            Assert.True(Enum.TryParse<Key>(item.Shortcut.Key, out _));
            Assert.NotEmpty(item.Shortcut.Help);
        });
    }

    [Fact]
    public void NoTwoShortcuts_UseTheSameKeys() =>
        Assert.Equal(All.Count(), All.DistinctBy(item => (item.Shortcut.Modifier, item.Shortcut.Key)).Count());
}
