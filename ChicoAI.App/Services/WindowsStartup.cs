using System.IO;
using System.Security;
using Microsoft.Win32;

namespace ChicoAI.App.Services;

/// <summary>Usa a lista de programas que o Windows abre no login. Vale só para o usuário atual.</summary>
public sealed class WindowsStartup(string program, string windowsKey) : IWindowsStartup
{
    private const string Name = "ChicoAI";

    private readonly string _command = $"\"{program}\"";
    private readonly string _startupKey = $@"{windowsKey}\Run";

    // Onde o Gerenciador de Tarefas anota os programas que o usuário desativou.
    private readonly string _blockedKey = $@"{windowsKey}\Explorer\StartupApproved\Run";

    public bool IsEnabled
    {
        get
        {
            try
            {
                using RegistryKey? startup = Registry.CurrentUser.OpenSubKey(_startupKey);
                return startup?.GetValue(Name) is string command
                    && string.Equals(command, _command, StringComparison.OrdinalIgnoreCase)
                    && !WasDisabled();
            }
            catch (Exception error) when (IsAccessError(error))
            {
                return false;
            }
        }
    }

    public bool SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey startup = Registry.CurrentUser.CreateSubKey(_startupKey);

            if (enabled)
            {
                startup.SetValue(Name, _command);
            }
            else
            {
                startup.DeleteValue(Name, throwOnMissingValue: false);
            }

            // A escolha feita aqui é mais nova que a do Gerenciador de Tarefas.
            using RegistryKey? blocked = Registry.CurrentUser.OpenSubKey(_blockedKey, writable: true);
            blocked?.DeleteValue(Name, throwOnMissingValue: false);
            return true;
        }
        catch (Exception error) when (IsAccessError(error))
        {
            return false;
        }
    }

    private bool WasDisabled()
    {
        using RegistryKey? blocked = Registry.CurrentUser.OpenSubKey(_blockedKey);

        // O primeiro byte é ímpar quando o programa está desativado.
        return blocked?.GetValue(Name) is byte[] { Length: > 0 } data && data[0] % 2 == 1;
    }

    private static bool IsAccessError(Exception error) =>
        error is UnauthorizedAccessException or SecurityException or IOException;
}
