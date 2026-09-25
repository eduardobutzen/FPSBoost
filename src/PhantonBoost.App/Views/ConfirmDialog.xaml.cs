using System.Windows;

namespace PhantonBoost.App.Views;

/// <summary>
/// Confirmacao de otimizacoes que tem contrapartida real. A caixa "Eu entendi" existe de
/// proposito: se o usuario vai trocar seguranca por FPS, a decisao precisa ser dele, e de
/// forma consciente, nao um clique no automatico.
/// </summary>
public partial class ConfirmDialog : Window
{
    private ConfirmDialog(string title, string message, string confirmText, bool requireAcknowledge)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;

        Acknowledge.Visibility = requireAcknowledge ? Visibility.Visible : Visibility.Collapsed;
        ConfirmButton.IsEnabled = !requireAcknowledge;
    }

    public static bool Show(
        Window? owner,
        string title,
        string message,
        string confirmText = "Aplicar",
        bool requireAcknowledge = true)
    {
        var dialog = new ConfirmDialog(title, message, confirmText, requireAcknowledge)
        {
            Owner = owner ?? Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true;
    }

    private void OnAcknowledgeChanged(object sender, RoutedEventArgs e) =>
        ConfirmButton.IsEnabled = Acknowledge.IsChecked == true;

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
