using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace ChicoAI.App.Views.Translator;

/// <summary>O painel do tradutor. Aqui ficam só o foco e a volta da rolagem ao começo.</summary>
public partial class TranslatorView : UserControl
{
    public TranslatorView()
    {
        InitializeComponent();
        IsVisibleChanged += OnVisibleChanged;
    }

    private void OnVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            // Espera o painel entrar na tela: antes disso, o campo ainda não aceita o teclado.
            Dispatcher.BeginInvoke(() => Keyboard.Focus(Field), DispatcherPriority.Input);
        }
    }

    // Uma tradução nova se lê do começo, mesmo que a anterior estivesse rolada.
    private void OnTranslationUpdated(object? sender, DataTransferEventArgs e) => Result.ScrollToTop();
}
