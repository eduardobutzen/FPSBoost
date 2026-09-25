using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.ViewModels;

public sealed class SessionItemViewModel(ApplySession session)
{
    public ApplySession Session { get; } = session;

    public string Title => $"Perfil {Session.ProfileName}";

    public string When => Session.StartedAt.ToString("dd/MM/yyyy 'as' HH:mm");

    public string Summary => Session.IsReverted
        ? $"Desfeita em {Session.RevertedAt:dd/MM/yyyy 'as' HH:mm}"
        : $"{Session.Snapshots.Count(s => s.Entries.Count > 0)} otimizacao(oes), "
          + $"{Session.ChangedValueCount} valor(es) do sistema alterado(s)";

    public string RestorePointLabel => Session.RestorePointCreated
        ? "Com ponto de restauracao do Windows"
        : Session.RestorePointNote ?? "Sem ponto de restauracao";

    public bool CanRevert => !Session.IsReverted && Session.ChangedValueCount > 0;

    public bool IsReverted => Session.IsReverted;

    /// <summary>Lista legivel do que foi mexido, para o usuario nao precisar confiar as cegas.</summary>
    public string ChangedItems => string.Join(", ",
        Session.Snapshots.Where(s => s.Entries.Count > 0).Select(s => s.TweakId));
}

/// <summary>
/// Historico do que o painel ja alterou. E a contrapartida honesta de um software que mexe
/// no Windows dos outros: tudo que foi feito esta listado, e tudo pode ser desfeito.
/// </summary>
public sealed partial class HistoryViewModel(AppServices services) : ObservableObject, INavigablePage
{
    public ObservableCollection<SessionItemViewModel> Sessions { get; } = [];

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public bool HasSessions => Sessions.Count > 0;

    public bool HasRevertableSessions => Sessions.Any(s => s.CanRevert);

    [RelayCommand]
    public Task LoadAsync()
    {
        Sessions.Clear();

        foreach (var session in services.Store.LoadAll())
        {
            Sessions.Add(new SessionItemViewModel(session));
        }

        StatusMessage = Sessions.Count == 0
            ? "O painel ainda nao alterou nada nesta maquina."
            : $"{Sessions.Count} aplicacao(oes) registrada(s).";

        OnPropertyChanged(nameof(HasSessions));
        OnPropertyChanged(nameof(HasRevertableSessions));

        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task RevertAsync(SessionItemViewModel item)
    {
        var confirmed = ConfirmDialog.Show(
            Application.Current.MainWindow,
            "Desfazer esta aplicacao?",
            $"Tudo que o perfil {item.Session.ProfileName} alterou em {item.When} volta ao estado "
            + "anterior, valor por valor.\n\n"
            + $"Sera revertido: {item.ChangedItems}",
            confirmText: "Desfazer",
            requireAcknowledge: false);

        if (!confirmed)
        {
            return;
        }

        await RunRevertAsync(
            engine => engine.RevertAsync(item.Session),
            $"Aplicacao de {item.When} desfeita.");
    }

    [RelayCommand]
    private async Task RevertAllAsync()
    {
        var pending = Sessions.Count(s => s.CanRevert);

        var confirmed = ConfirmDialog.Show(
            Application.Current.MainWindow,
            "Desfazer tudo?",
            $"Todas as {pending} aplicacao(oes) ainda ativas serao desfeitas, da mais recente para "
            + "a mais antiga. Seu Windows volta ao estado em que estava antes do painel.",
            confirmText: "Desfazer tudo",
            requireAcknowledge: false);

        if (!confirmed)
        {
            return;
        }

        await RunRevertAsync(
            engine => engine.RevertAllAsync(),
            "Tudo que o painel alterou foi desfeito.");
    }

    private async Task RunRevertAsync(
        Func<TweakEngine, Task<IReadOnlyList<string>>> revert,
        string successMessage)
    {
        IsBusy = true;

        try
        {
            var (_, engine) = await services.EnsureReadyAsync();
            var failures = await revert(engine);

            await LoadAsync();

            StatusMessage = failures.Count == 0
                ? successMessage + " Reinicie o Windows para que tudo volte ao normal."
                : $"Revertido com {failures.Count} falha(s): {string.Join("; ", failures)}";
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao reverter.", ex);
            StatusMessage = $"Nao foi possivel reverter: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
