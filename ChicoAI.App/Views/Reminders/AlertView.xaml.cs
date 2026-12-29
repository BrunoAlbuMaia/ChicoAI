using System.Windows.Controls;

namespace ChicoAI.App.Views.Reminders;

/// <summary>O alerta de um lembrete. Não pede o teclado, porque se abre sozinho.</summary>
public partial class AlertView : UserControl
{
    public AlertView()
    {
        InitializeComponent();
    }
}
