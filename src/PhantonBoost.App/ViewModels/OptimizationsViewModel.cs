using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Tweaks;

namespace PhantonBoost.App.ViewModels;

/// <summary>
/// Um filtro da barra lateral. Guarda o proprio criterio, entao filtrar por jogo e filtrar
/// por tipo sao a mesma mecanica com predicados diferentes.
/// </summary>
public sealed partial class FilterItemViewModel(string label, string glyph, Func<ITweak, bool> matches)
    : ObservableObject
{
    public string Label { get; } = label;

    public string Glyph { get; } = glyph;

    public Func<ITweak, bool> Matches { get; } = matches;

    [ObservableProperty]
    private bool _isSelected;

    /// <summary>Quantas otimizacoes caem neste filtro. Vai no contador ao lado do nome.</summary>
    [ObservableProperty]
    private int _count;
}

/// <summary>Um perfil pronto, na barra de cima.</summary>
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

    private FilterItemViewModel _activeFilter;

    public OptimizationsViewModel(AppServices services)
    {
        _services = services;

        // Dois eixos que respondem perguntas diferentes: "para qual jogo?" e "o que ela
        // mexe?". Antes eles se cruzavam - havia "Geral do sistema" no primeiro e
        // "Jogos" no segundo, que sao os dois lados da mesma divisao, entao a soma de um
        // eixo reaparecia no outro. Agora o primeiro so fala de alcance e o segundo so
        // de assunto.
        GameFilters =
        [
            new("Todas", "\uE71D", _ => true),
            new("Counter-Strike 2", "\uE7FC", t => t.Games.HasFlag(GameTag.Cs2) && t.Games != GameTag.General),
            new("Fortnite", "\uE7FC", t => t.Games.HasFlag(GameTag.Fortnite) && t.Games != GameTag.General),
            new("GTA V", "\uE7FC", t => t.Games.HasFlag(GameTag.GtaV) && t.Games != GameTag.General),
            new("Vale para todos", "\uE713", t => t.Games == GameTag.General)
        ];

        CategoryFilters =
        [
            new("Energia", "\uE945", t => t.Category == TweakCategory.Power),
            new("Windows", "\uE713", t => t.Category == TweakCategory.System),
            new("Placa de video", "\uE950", t => t.Category == TweakCategory.Gpu),
            new("Monitor", "\uE7F4", t => t.Category == TweakCategory.Display),
            new("Rede", "\uE774", t => t.Category == TweakCategory.Network),
            new("Disco", "\uEDA2", t => t.Category == TweakCategory.Storage),
            new("Inicializacao", "\uE768", t => t.Category == TweakCategory.Startup),
            new("Mouse e teclado", "\uE765", t => t.Category == TweakCategory.Input),
            new("Privacidade", "\uE72E", t => t.Category == TweakCategory.Privacy),
            new("Interface", "\uE790", t => t.Category == TweakCategory.Interface),
            new("Arquivos de jogo", "\uE7FC", t => t.Category == TweakCategory.Game)
        ];

        _activeFilter = GameFilters[0];
        _activeFilter.IsSelected = true;

    }

    /// <summary>
    /// Otimizacoes que passam pelo filtro atual.
    /// <para>
    /// A ordenacao e o agrupamento por jogo sao declarados no XAML, e o filtro e feito
    /// reconstruindo esta lista. A versao anterior usava uma view com filtro e Refresh, e
    /// aquilo estourava dentro do proprio WPF ao reordenar com a lista ja ligada a tela.
    /// Reconstruir vinte e quatro itens custa nada e nao tem misterio.
    /// </para>
    /// </summary>
    public ObservableCollection<TweakItemViewModel> VisibleTweaks { get; } = [];

    public IReadOnlyList<FilterItemViewModel> GameFilters { get; }

    public IReadOnlyList<FilterItemViewModel> CategoryFilters { get; }

    public IReadOnlyList<ProfileOptionViewModel> Profiles { get; } =
        TweakProfile.All.Select(p => new ProfileOptionViewModel(p)).ToList();

    [ObservableProperty]
    private bool _isApplying;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _sidebarSummary = string.Empty;

    [ObservableProperty]
    private bool _rebootPending;

    public int SelectedCount => _allTweaks.Count(t => t.IsSelected);

    public string ApplyButtonText => SelectedCount == 0 ? "Aplicar" : $"Aplicar {SelectedCount}";

    public bool CanApply => SelectedCount > 0 && !IsApplying;

    [RelayCommand]
    public async Task LoadAsync()
    {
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

            RefreshCounts();
            ApplyFilter();
            UpdateStatusLine();
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao carregar as otimizacoes.", ex);
            StatusMessage = $"Nao foi possivel ler o estado das otimizacoes: {ex.Message}";
        }
    }

    [RelayCommand]
    private void SelectFilter(FilterItemViewModel filter)
    {
        foreach (var item in GameFilters.Concat(CategoryFilters))
        {
            item.IsSelected = ReferenceEquals(item, filter);
        }

        _activeFilter = filter;
        ApplyFilter();
        UpdateStatusLine();
    }

    /// <summary>
    /// Marca as otimizacoes do perfil escolhido, respeitando o filtro ativo: quem esta
    /// olhando so CS2 nao deve sair daqui com ajuste de GTA V marcado sem ter visto.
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
                              && _activeFilter.Matches(item.Tweak)
                              && wanted.Contains(item.Tweak.Id);
        }
    }

    [RelayCommand]
    private void ClearSelection()
    {
        foreach (var profile in Profiles)
        {
            profile.IsSelected = false;
        }

        foreach (var item in _allTweaks)
        {
            item.IsSelected = false;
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
        var needConsent = chosen.Where(t => t.IsAdvanced || t.HasConsentWarning).ToList();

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
        var warnings = items.Select(t => t.ConsentWarning is { } warning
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

    private void ApplyFilter()
    {
        VisibleTweaks.Clear();

        foreach (var item in _allTweaks.Where(t => _activeFilter.Matches(t.Tweak)))
        {
            VisibleTweaks.Add(item);
        }
    }

    private void RefreshCounts()
    {
        foreach (var filter in GameFilters.Concat(CategoryFilters))
        {
            filter.Count = _allTweaks.Count(t => filter.Matches(t.Tweak));
        }
    }

    private void UpdateStatusLine()
    {
        var visible = _allTweaks.Where(t => _activeFilter.Matches(t.Tweak)).ToList();
        var active = visible.Count(t => t.IsApplied);
        var available = visible.Count(t => t.IsAvailable);

        StatusMessage = $"{active} de {available} otimizacoes disponiveis ja estao ativas em {_activeFilter.Label}.";
        SidebarSummary = $"{_allTweaks.Count(t => t.IsApplied)} de {_allTweaks.Count} ativas";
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
