using System.Windows;
using System.Windows.Threading;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Gpu;

namespace PhantonBoost.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AppPaths.EnsureCreated();
        AppLog.Info($"PhantonBoost iniciado (versao {typeof(App).Assembly.GetName().Version}).");

        // Ensina o restaurador generico a desfazer perfis de driver NVIDIA.
        NvidiaGameProfileTweak.RegisterRestoreHandler();

        // Um tweak que falha nao pode derrubar o painel com o sistema meio alterado:
        // o erro vai para o log e para a tela, e o usuario continua podendo reverter.
        DispatcherUnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppLog.Error("Excecao nao tratada fora da UI.", args.ExceptionObject as Exception);

        base.OnStartup(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("Excecao nao tratada na interface.", e.Exception);

        MessageBox.Show(
            $"Algo deu errado:\n\n{e.Exception.Message}\n\nO detalhe foi gravado em:\n{AppPaths.Logs}",
            "PhantonBoost",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLog.Info("PhantonBoost encerrado.");
        base.OnExit(e);
    }
}
