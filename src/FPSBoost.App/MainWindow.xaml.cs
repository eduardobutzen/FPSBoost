using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FPSBoost.App;

public partial class MainWindow : Window
{
    /// <summary>DWMWA_USE_IMMERSIVE_DARK_MODE</summary>
    private const int UseImmersiveDarkMode = 20;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyDarkTitleBar();
    }

    /// <summary>
    /// Sem isto a barra de titulo fica branca em cima de um app todo escuro.
    /// Falha em silencio no Windows 10 antigo, onde o atributo nao existe.
    /// </summary>
    private void ApplyDarkTitleBar()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var enabled = 1;
            DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref enabled, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // Barra de titulo clara nao impede o painel de funcionar.
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
