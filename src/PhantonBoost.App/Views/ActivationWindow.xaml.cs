using System.Windows;
using System.Windows.Input;
using PhantonBoost.App.ViewModels;

namespace PhantonBoost.App.Views;

public partial class ActivationWindow : Window
{
    private readonly ActivationViewModel _modelo;

    public ActivationWindow(ActivationViewModel modelo)
    {
        InitializeComponent();

        _modelo = modelo;
        DataContext = modelo;

        modelo.RequestClose = () => DialogResult = true;

        // A janela nao tem barra de titulo; sem isto ela nao pode ser movida.
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        };

    }

    /// <summary>
    /// Verdadeiro quando o app pode seguir. Nao se chama Activated porque isso
    /// esconderia o evento Window.Activated, que e outra coisa inteiramente.
    /// </summary>
    public bool LicenseActivated => _modelo.Activated;

    private void OnSair(object sender, RoutedEventArgs e)
    {
        // Fecha sem ativar. O App encerra em seguida: sem licenca nao ha o que mostrar.
        DialogResult = false;
    }
}
