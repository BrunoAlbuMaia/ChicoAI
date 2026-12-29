using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChicoAI.App.ViewModels.Config;

namespace ChicoAI.App.Views.Config;

/// <summary>As linhas da seção Conexão.</summary>
public partial class ConnectionSectionView : UserControl
{
    public ConnectionSectionView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ConnectionSectionViewModel section)
        {
            TokenField.Password = section.ApiToken;
            AiKeyField.Password = section.AiKey;
        }
    }

    private void OnAddressLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        AddressField.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

    private void OnAiModelLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        AiModelField.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

    private void OnAiKeyLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is ConnectionSectionViewModel section)
        {
            section.AiKey = AiKeyField.Password;
        }
    }

    private void OnTokenLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is ConnectionSectionViewModel section)
        {
            section.ApiToken = TokenField.Password;
        }
    }
}
