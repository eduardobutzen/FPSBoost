using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PhantonBoost.App;

public partial class MainWindow : Window
{
    private const int UseImmersiveDarkMode = 20;
    private const int WindowCornerPreference = 33;

    /// <summary>DWMWCP_ROUND: cantos arredondados do Windows 11.</summary>
    private const int RoundCorners = 2;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyWindowStyling();
    }

    /// <summary>
    /// A janela nao usa a moldura do Windows, entao os cantos arredondados vem do proprio
    /// DWM. Em Windows 10 o atributo nao existe e a janela fica quadrada, que e aceitavel -
    /// nada disso impede o painel de funcionar.
    /// </summary>
    private void ApplyWindowStyling()
    {
        var handle = new WindowInteropHelper(this).Handle;

        TrySetAttribute(handle, UseImmersiveDarkMode, 1);
        TrySetAttribute(handle, WindowCornerPreference, RoundCorners);
    }

    private static void TrySetAttribute(IntPtr handle, int attribute, int value)
    {
        try
        {
            DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // Versao de Windows sem esse atributo: so muda a aparencia da borda.
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
