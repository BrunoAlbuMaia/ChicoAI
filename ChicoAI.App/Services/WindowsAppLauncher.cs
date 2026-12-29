using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Abre um app como o menu Iniciar faria. Nunca pede para abrir como administrador.</summary>
public sealed class WindowsAppLauncher : IAppLauncher
{
    public Task<bool> OpenAsync(AppEntry app) => ShellThread.RunAsync(() => Open(app.Target));

    private static bool Open(string target)
    {
        // Sem conferir antes, o Windows poderia mostrar a própria janela de erro.
        if (!ShellItems.Exists(target))
        {
            return false;
        }

        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(target)
            {
                UseShellExecute = true,

                // Alguns programas procuram os próprios arquivos na pasta em que começam.
                WorkingDirectory = File.Exists(target) ? Path.GetDirectoryName(target) : ""
            });
            return true;
        }
        catch (Exception error) when (error is Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
