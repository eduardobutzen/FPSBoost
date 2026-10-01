using System.Windows;
using System.Windows.Threading;
using PhantonBoost.App.Services;
using PhantonBoost.App.ViewModels;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Gpu;
using PhantonBoost.Licensing;
using Velopack;

namespace PhantonBoost.App;

public partial class App : Application
{
    /// <summary>
    /// O ponto de entrada, escrito a mao.
    /// <para>
    /// O WPF geraria um <c>Main</c> sozinho, e foi assim por muito tempo. Deixou de
    /// servir quando entrou o instalador: ele reexecuta o proprio programa com
    /// argumentos proprios para criar atalho, migrar versao e desinstalar, e essas
    /// passagens precisam terminar e sair <b>antes</b> de o WPF existir. Em
    /// <c>OnStartup</c> ja seria tarde - a aplicacao estaria montada, e instalar
    /// abriria janela.
    /// </para>
    /// </summary>
    [STAThread]
    public static void Main()
    {
        VelopackApp.Build().Run();

        /*
         * A elevacao vem depois do gancho, e nao do manifesto.
         *
         * O instalador executa este programa sem elevacao para criar atalho e
         * registrar a versao. Se o manifesto exigisse administrador, o Windows
         * recusaria inicia-lo e a instalacao terminaria pela metade - foi o que
         * aconteceu. Aqui o gancho ja rodou e saiu; quem chega nesta linha e o
         * painel de verdade.
         */
        switch (Elevacao.Garantir())
        {
            case Elevacao.Decisao.Relancado:
                return;

            case Elevacao.Decisao.Recusado:
                MessageBox.Show(
                    "O PhantomBoost precisa de permissao de administrador para mexer em "
                    + "plano de energia, servicos e registro do Windows. Sem ela nao ha o "
                    + "que o painel possa fazer."
                    + Environment.NewLine + Environment.NewLine
                    + "Abra de novo e escolha Sim.",
                    "PhantomBoost",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
        }

        var app = new App();

        app.InitializeComponent();
        app.Run();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        AppPaths.EnsureCreated();
        AppLog.Info($"PhantomBoost iniciado (versao {typeof(App).Assembly.GetName().Version}).");

        // Ensina o restaurador generico a desfazer perfis de driver NVIDIA.
        NvidiaGameProfileTweak.RegisterRestoreHandler();

        // Um tweak que falha nao pode derrubar o painel com o sistema meio alterado:
        // o erro vai para o log e para a tela, e o usuario continua podendo reverter.
        DispatcherUnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            AppLog.Error("Excecao nao tratada fora da UI.", args.ExceptionObject as Exception);

        if (!PassouPelaLicenca())
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
    }

    private LicenseService? _licencas;

    /// <summary>
    /// Portao de licenca, antes de a janela principal existir.
    /// <para>
    /// Roda somente com o que esta em disco - nada de rede aqui. A abertura do app nao
    /// pode depender de conexao: quem pagou e esta sem internet continua entrando ate o
    /// token vencer, e a revalidacao acontece depois, em segundo plano.
    /// </para>
    /// </summary>
    private bool PassouPelaLicenca()
    {
        _licencas = new LicenseService(
            new LicenseClient(LicenseConfig.BaseAddress),
            new LicenseStore(),
            LicenseConfig.PublicKeys,
            new BrowserAuthorization(LicenseConfig.BaseAddress));

        // A janela principal e montada pelo XAML e nao recebe isto por construtor.
        Sessao.Licencas = _licencas;

        var estado = _licencas.Check();

        if (estado.CanUseApp)
        {
            AppLog.Info($"Licenca valida ate {estado.Claims?.ExpiresOn:u}.");
            RevalidarEmSegundoPlano();

            return true;
        }

        var modelo = new ActivationViewModel(_licencas);
        modelo.Prepare(estado);

        var janela = new ActivationWindow(modelo);

        // ShowDialog trava ate o cliente ativar ou desistir. E de proposito: nao ha
        // painel para mostrar sem licenca.
        janela.ShowDialog();

        if (!janela.LicenseActivated)
        {
            AppLog.Info("Ativacao cancelada pelo usuario.");
            return false;
        }

        AppLog.Info("Licenca ativada nesta maquina.");

        return true;
    }

    /// <summary>
    /// Revalida sem segurar a abertura. Falha aqui nao aparece na tela: o token em
    /// disco ainda vale, e incomodar o cliente com um erro que nao muda nada seria
    /// ruido.
    /// </summary>
    private void RevalidarEmSegundoPlano()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var estado = await _licencas!.RefreshAsync();

                if (estado.State == LicenseState.Refused)
                {
                    AppLog.Warn($"Licenca recusada na revalidacao: {estado.Message}");
                }
            }
            catch (Exception ex)
            {
                AppLog.Debug($"Revalidacao falhou: {ex.Message}");
            }
        });
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("Excecao nao tratada na interface.", e.Exception);

        MessageBox.Show(
            $"Algo deu errado:\n\n{e.Exception.Message}\n\nO detalhe foi gravado em:\n{AppPaths.Logs}",
            "PhantomBoost",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLog.Info("PhantomBoost encerrado.");
        base.OnExit(e);
    }
}
