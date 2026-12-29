using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Lista os apps do menu Iniciar, com os da Microsoft Store.</summary>
public sealed class WindowsAppCatalog : IAppCatalog
{
    private const string AppsFolder = "shell:AppsFolder";

    public async Task<IReadOnlyList<AppEntry>> ListAsync()
    {
        try
        {
            return await ShellThread.RunAsync(List);
        }
        catch (Exception error) when (ShellItems.IsShellError(error))
        {
            return [];
        }
    }

    // Alguns programas põem no menu Iniciar um link para o próprio site, que não é um app.
    private static IReadOnlyList<AppEntry> List() =>
    [
        .. ShellItems.ListFolder(AppsFolder)
            .Where(item => !item.Address.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            .Select(item => new AppEntry(item.Name, $@"{AppsFolder}\{item.Address}"))
            .OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase)
    ];
}
