using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FPSBoost.App.Services;
using FPSBoost.App.Views;
using FPSBoost.Core.Engine;
using FPSBoost.Core.Infrastructure;
using FPSBoost.Core.Tweaks;
using FPSBoost.Tweaks;

namespace FPSBoost.App.ViewModels;

/// <summary>Um perfil pronto na barra de escolha.</summary>
public sealed partial class ProfileOptionViewModel(TweakProfile profile) : ObservableObject
{
    public TweakProfile Profile { get; } = profile;

    public string Name => Profile.Name;

    public string Tagline => Profile.Tagline;

    public string Description => Profile.Description;

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// Tela de otimizacoes do Windows. O fluxo e sempre o mesmo: mostrar o estado atual,
/// deixar o usuario escolher, avisar do que tem contrapartida, aplicar gravando o estado
/// anterior e so entao dizer que terminou.
/// </summary>
public sealed partial class OptimizationsViewModel(AppServices services) : ObservableObject, INavigablePage
{
    public ObservableCollection<TweakItemViewModel> Tweaks { get; } = [];

    public IReadOnlyList<ProfileOptionViewModel> Profiles { get; } =
        TweakProfile.All.Select(p => new ProfileOptionViewModel(p)).ToList();

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isApplying;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _rebootPending;

    public int SelectedCount => Tweaks.Count(t => t.IsSelected);

    public string ApplyButtonText => SelectedCount == 0
        ? "Selecione ao menos uma otimizacao"
        : $"Aplicar {SelectedCount} otimizacao(oes)";

    public bool CanApply => SelectedCount > 0 && !IsApplying;

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsLoading = true;

        try
        {
            var (_, engine) = await services.EnsureReadyAsync();
            var statuses = await engine.DetectAllAsync();

            if (Tweaks.Count == 0)
            {
                foreach (var status in statuses)
                {
                    var item = new TweakItemViewModel(status);
                    item.PropertyChanged += OnItemChanged;
                    Tweaks.Add(item);
                }
            }
            else
            {
                // Atualiza no lugar para nao perder o que o usuario ja tinha marcado.
                foreach (var status in statuses)
                {
                    Tweaks.FirstOrDefault(t => t.Tweak.Id == status.Tweak.Id)?.Update(status);
                }
            }

            UpdateStatusLine();
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao carregar as otimizacoes.", ex);
            StatusMessage = $"Nao foi possivel ler o estado das otimizacoes: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void SelectProfile(ProfileOptionViewModel option)
    {
        foreach (var profile in Profiles)
        {
            profile.IsSelected = ReferenceEquals(profile, option);
        }

        var wanted = option.Profile
            .SelectFrom(Tweaks.Select(t => t.Tweak))
            .Select(t => t.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var item in Tweaks)
        {
            item.IsSelected = item.CanSelect && wanted.Contains(item.Tweak.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        var chosen = Tweaks.Where(t => t.IsSelected).ToList();
        if (chosen.Count == 0)
        {
            return;
        }

        var advanced = chosen.Where(t => t.IsAdvanced).ToList();

        if (advanced.Count > 0 && !ConfirmAdvanced(advanced))
        {
            return;
        }

        IsApplying = true;
        ApplyCommand.NotifyCanExecuteChanged();

        try
        {
            var (_, engine) = await services.EnsureReadyAsync();

            var progress = new Progress<ApplyProgress>(p =>
                BusyMessage = $"Aplicando {p.Current} de {p.Total}: {p.TweakName}");

            var profileName = Profiles.FirstOrDefault(p => p.IsSelected)?.Name ?? "Personalizado";

            // Ponto de restauracao sempre que houver otimizacao com contrapartida.
            var report = await engine.ApplyAsync(
                chosen.Select(t => t.Tweak).ToList(),
                profileName,
                createRestorePoint: advanced.Count > 0,
                progress);

            await LoadAsync();
            ReportResult(report);
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao aplicar otimizacoes.", ex);
            StatusMessage = $"A aplicacao parou com erro: {ex.Message}";
        }
        finally
        {
            IsApplying = false;
            BusyMessage = string.Empty;
            ApplyCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    /// Junta os avisos de todas as otimizacoes com contrapartida numa confirmacao so.
    /// Uma caixa por item seria ignorada no automatico, que e exatamente o que nao pode
    /// acontecer com algo como desligar a Integridade de Memoria.
    /// </summary>
    private static bool ConfirmAdvanced(IReadOnlyList<TweakItemViewModel> advanced)
    {
        var warnings = advanced
            .Select(t => t.Tweak.ConsentWarning is { } warning
                ? $"{t.Name}\n{warning}"
                : $"{t.Name}\n{t.Description}")
            .ToList();

        var message = string.Join("\n\n", warnings)
                      + "\n\nUm ponto de restauracao do Windows sera criado antes de aplicar, e tudo "
                      + "isto pode ser desfeito na aba Historico.";

        return ConfirmDialog.Show(
            Application.Current.MainWindow,
            advanced.Count == 1
                ? "Esta otimizacao tem contrapartida"
                : $"{advanced.Count} otimizacoes tem contrapartida",
            message);
    }

    private void ReportResult(ApplyReport report)
    {
        RebootPending = report.Session.RequiresReboot;

        var parts = new List<string>();

        parts.Add(report.AppliedCount == 0
            ? "Nada foi alterado: as otimizacoes escolhidas ja estavam ativas."
            : $"{report.AppliedCount} otimizacao(oes) aplicada(s), "
              + $"{report.Session.ChangedValueCount} valor(es) do sistema alterado(s) e guardado(s).");

        if (report.Session.RestorePointCreated)
        {
            parts.Add("Ponto de restauracao criado.");
        }
        else if (report.Session.RestorePointNote is { } note)
        {
            parts.Add(note);
        }

        if (report.HasFailures)
        {
            parts.Add($"Falhas: {string.Join("; ", report.Failures)}");
        }

        StatusMessage = string.Join(" ", parts);
    }

    private void UpdateStatusLine()
    {
        var active = Tweaks.Count(t => t.IsApplied);
        var available = Tweaks.Count(t => t.IsAvailable);

        StatusMessage = $"{active} de {available} otimizacoes disponiveis estao ativas nesta maquina.";
    }

    private void OnItemChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TweakItemViewModel.IsSelected))
        {
            return;
        }

        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(ApplyButtonText));
        OnPropertyChanged(nameof(CanApply));
        ApplyCommand.NotifyCanExecuteChanged();
    }
}
