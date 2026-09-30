using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Licensing;

namespace PhantonBoost.App.ViewModels;

/// <summary>
/// A tela que manda o cliente autorizar a maquina.
/// <para>
/// E a primeira coisa que um cliente pagante ve depois de instalar, e provavelmente a
/// unica vez que vai ve-la. Se ela falhar, a compra virou chamado de suporte - por isso
/// cada recusa aqui diz o que fazer em seguida, e nao apenas o que deu errado.
/// </para>
/// </summary>
public sealed partial class ActivationViewModel(LicenseService licencas) : ObservableObject
{
    /// <summary>Verdadeiro quando o app pode abrir. A janela fecha sozinha.</summary>
    public bool Activated { get; private set; }

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _error;

    /// <summary>
    /// Mostrada quando o token venceu por falta de internet, e nao por cancelamento.
    /// A tela e a mesma, mas o texto muda: dizer "cancelada" para quem so ficou sem
    /// conexao seria acusar o cliente de algo que nao aconteceu.
    /// </summary>
    [ObservableProperty]
    private string? _notice;

    public bool HasError => Error is not null;

    public bool HasNotice => Notice is not null;

    public bool CanActivate => !IsBusy;

    /// <summary>A maquina que sera vinculada, para o cliente reconhecer onde esta ativando.</summary>
    public string MachineLabel => Environment.MachineName;

    /// <summary>Prepara a tela para o estado em que o app se encontra.</summary>
    public void Prepare(LicenseStatus estado)
    {
        Notice = estado.State == LicenseState.NeedsInternet ? estado.Message : null;
        Error = estado.State == LicenseState.Refused ? estado.Message : null;
    }

    [RelayCommand(CanExecute = nameof(CanActivate))]
    private async Task AuthorizeAsync()
    {
        IsBusy = true;
        Error = null;
        Notice = null;

        try
        {
            // Abre o navegador e fica esperando o cliente autorizar. Pode demorar:
            // ele talvez precise criar conta e confirmar e-mail no meio do caminho.
            var estado = await licencas.AuthorizeAsync();

            if (estado.CanUseApp)
            {
                Activated = true;
                RequestClose?.Invoke();

                return;
            }

            // Desistir nao e erro: se o cliente fechou o navegador, a tela so volta ao
            // estado inicial em silencio.
            Error = estado.Message;
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao ativar a licenca.", ex);
            Error = "Nao foi possivel concluir agora. Confira sua conexao e tente de novo.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>A janela se fecha sozinha quando a ativacao da certo.</summary>
    public Action? RequestClose { get; set; }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanActivate));
        AuthorizeCommand.NotifyCanExecuteChanged();
    }

    partial void OnErrorChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnNoticeChanged(string? value) => OnPropertyChanged(nameof(HasNotice));
}
