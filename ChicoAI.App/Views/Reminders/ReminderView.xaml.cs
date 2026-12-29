using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ChicoAI.App.Views.Reminders;

/// <summary>O painel de criar um lembrete. Aqui fica só o foco.</summary>
public partial class ReminderView : UserControl
{
    public ReminderView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibleChanged;
    }

    // O botão apagado leva o teclado junto. De volta ao campo, o Esc e o Enter continuam funcionando.
    private void OnDeleteClick(object sender, RoutedEventArgs e) => Keyboard.Focus(Field);

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            // Espera o painel entrar na tela: antes disso, o campo ainda não aceita o teclado.
            Dispatcher.BeginInvoke(() => Keyboard.Focus(Field), DispatcherPriority.Input);
        }
    }
}
