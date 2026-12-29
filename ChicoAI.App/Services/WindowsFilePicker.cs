using System.Windows;
using Microsoft.Win32;

namespace ChicoAI.App.Services;

/// <summary>Mostra a janela de abrir arquivo do Windows.</summary>
public sealed class WindowsFilePicker : IFilePicker
{
    public string? PickApp()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Escolher um app",
            Filter = "Programas e atalhos|*.exe;*.lnk",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),

            // Um atalho pode ter opções próprias, que se perderiam se o Windows o trocasse pelo programa.
            DereferenceLinks = false
        };

        // Com a janela do Chico como dona, esta fica na frente dele.
        return dialog.ShowDialog(Application.Current.MainWindow) is true ? dialog.FileName : null;
    }
}
