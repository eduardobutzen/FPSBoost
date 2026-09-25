namespace PhantonBoost.App.ViewModels;

/// <summary>
/// Tela que precisa reler o sistema ao ser aberta. O estado do Windows muda por fora do
/// painel - o proprio Windows reativa coisas - entao navegar de volta tem que mostrar o
/// que e verdade agora, nao o que era verdade quando o app abriu.
/// </summary>
public interface INavigablePage
{
    Task LoadAsync();
}
