using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FPSBoost.App.Services;
using FPSBoost.App.Views;
using FPSBoost.Core.Engine;
using FPSBoost.Core.Infrastructure;
using FPSBoost.Core.Tweaks;
using FPSBoost.Tweaks;

namespace FPSBoost.App.ViewModels;

/// <summary>Um jogo na barra de filtro.</summary>
public sealed partial class GameFilterViewModel(string label, GameTag tag) : ObservableObject
{
    public string Label { get; } = label;

    public GameTag Tag { get; } = tag;

    [ObservableProperty]
    private bool _isSelected;
}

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
/// Tela de otimizacoes. O fluxo e sempre o mesmo: mostrar o estado atual, deixar o usuario
/// escolher, avisar do que tem contrapartida, aplicar gravando o estado anterior e so entao
/// dizer que terminou.
/// </summary>
public sealed partial class OptimizationsViewModel : ObservableObject, INavigablePage
{
    private readonly AppServices _services;
    private readonly ObservableCollection<TweakItemViewModel> _allTweaks = [];

    private GameTag _activeFilter = GameTag.General;

    public OptimizationsViewModel(AppServices services)
    {
        _services = services;

        var view = new CollectionViewSource { Source = _allTweaks }.View;

        // Jogos primeiro, ajustes gerais por ultimo.
        view.SortDescriptions.Add(new SortDescription(nameof(TweakItemViewModel.GroupOrder), ListSortDirection.Ascending));
        view.SortDescriptions.Add(new SortDescription(nameof(TweakItemViewModel.Name), ListSortDirection.Ascending));

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(TweakItemViewModel.GroupLabel)));
        view.Filter = item => item is TweakItemViewModel tweak && tweak.Tweak.Games.Matches(_activeFilter);

        Tweaks = view;
        GameFilters[0].IsSelected = true;
    }

    /// <summary>
    /// Lista agrupada por jogo e filtrada pelo jogo escolhido. Agrupar importa porque o
    /// catalogo mistura ajuste do Windows, que vale para tudo, com ajuste de arquivo de
    /// configuracao, que so vale para um titulo - e o usuario precisa enxergar essa diferenca.
    /// </summary>
    public ICollectionView Tweaks { get; }

    public IReadOnlyList<GameFilterViewModel> GameFilters { get; } =
    [
        new("Todos", GameTag.General),
        new("CS2", GameTag.Cs2),
        new("Fortnite", GameTag.Fortnite),
        new("GTA V", GameTag.GtaV)
    ];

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

    public int SelectedCount => _allTweaks.Count(t => t.IsSelected);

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
            var (_, engine) = await _services.EnsureReadyAsync();
            var statuses = await engine.DetectAllAsync();

            if (_allTweaks.Count == 0)
            {
                foreach (var status in statuses)
                {
                    var item = new TweakItemViewModel(status);
                    item.PropertyChanged += OnItemChanged;
                    _allTweaks.Add(item);
                }
            }
            else
            {
                // Atualiza no lugar para nao perder o que o usuario ja tinha marcado.
                foreach (var status in statuses)
                {
                    _allTweaks.FirstOrDefault(t => t.Tweak.Id == status.Tweak.Id)?.Update(status);
                }
            }

            Tweaks.Refresh();
            UpdateStatusLine();
            _services.UpdateScore(statuses);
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
    private void SelectGame(GameFilterViewModel filter)
    {
        foreach (var game in GameFilters)
        {
            game.IsSelected = ReferenceEquals(game, filter);
        }

        _activeFilter = filter.Tag;
        Tweaks.Refresh();
        UpdateStatusLine();
    }

    /// <summary>
    /// Marca as otimizacoes do perfil escolhido, respeitando o filtro de jogo ativo: quem
    /// esta olhando so CS2 nao deve sair daqui com ajuste de GTA V marcado sem ter visto.
    /// </summary>
    [RelayCommand]
    private void SelectProfile(ProfileOptionViewModel option)
    {
        foreach (var profile in Profiles)
        {
            profile.IsSelected = ReferenceEquals(profile, option);
        }

        var wanted = option.Profile
            .SelectFrom(_allTweaks.Select(t => t.Tweak))
            .Select(t => t.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var item in _allTweaks)
        {
            item.IsSelected = item.CanSelect
                              && item.Tweak.Games.Matches(_activeFilter)
                              && wanted.Contains(item.Tweak.Id);
        }
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        var chosen = _allTweaks.Where(t => t.IsSelected).ToList();
        if (chosen.Count == 0)
        {
            return;
        }

        // Alguns ajustes seguros tambem tem contrapartida a declarar - o preset do GTA V
        // deixa o jogo visivelmente mais feio, e isso merece confirmacao igual.
        var needConsent = chosen.Where(t => t.IsAdvanced || t.Tweak.ConsentWarning is not null).ToList();

        if (needConsent.Count > 0 && !ConfirmConsent(needConsent))
        {
            return;
        }

        IsApplying = true;
        ApplyCommand.NotifyCanExecuteChanged();

        try
        {
            var (_, engine) = await _services.EnsureReadyAsync();

            var progress = new Progress<ApplyProgress>(p =>
                BusyMessage = $"Aplicando {p.Current} de {p.Total}: {p.TweakName}");

            var profileName = Profiles.FirstOrDefault(p => p.IsSelected)?.Name ?? "Personalizado";

            var report = await engine.ApplyAsync(
                chosen.Select(t => t.Tweak).ToList(),
                profileName,
                createRestorePoint: chosen.Any(t => t.IsAdvanced),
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
    /// Junta os avisos numa confirmacao so. Uma caixa por item seria clicada no automatico,
    /// que e exatamente o que nao pode acontecer com desligar a Integridade de Memoria.
    /// </summary>
    private static bool ConfirmConsent(IReadOnlyList<TweakItemViewModel> items)
    {
        var warnings = items.Select(t => t.Tweak.ConsentWarning is { } warning
            ? $"{t.Name}\n{warning}"
            : $"{t.Name}\n{t.Description}");

        var message = string.Join("\n\n", warnings)
                      + "\n\nTudo isto pode ser desfeito na aba Historico.";

        return ConfirmDialog.Show(
            Application.Current.MainWindow,
            items.Count == 1
                ? "Esta otimizacao tem contrapartida"
                : $"{items.Count} otimizacoes tem contrapartida",
            message);
    }

    private void ReportResult(ApplyReport report)
    {
        RebootPending = report.Session.RequiresReboot;

        var parts = new List<string>
        {
            report.AppliedCount == 0
                ? "Nada foi alterado: as otimizacoes escolhidas ja estavam ativas."
                : $"{report.AppliedCount} otimizacao(oes) aplicada(s), "
                  + $"{report.Session.ChangedValueCount} alteracao(oes) guardada(s) para reversao."
        };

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
        var visible = _allTweaks.Where(t => t.Tweak.Games.Matches(_activeFilter)).ToList();
        var active = visible.Count(t => t.IsApplied);
        var available = visible.Count(t => t.IsAvailable);

        StatusMessage = $"{active} de {available} otimizacoes disponiveis estao ativas.";
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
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
