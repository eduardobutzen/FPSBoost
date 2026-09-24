using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FPSBoost.App.Services;
using FPSBoost.Core.Infrastructure;

namespace FPSBoost.App.ViewModels;

public sealed partial class NavEntry : ObservableObject
{
    public required string Title { get; init; }

    /// <summary>Glifo de Segoe Fluent Icons / Segoe MDL2 Assets.</summary>
    public required string Glyph { get; init; }

    public required ObservableObject Page { get; init; }

    [ObservableProperty]
    private bool _isSelected;
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly AppServices _services = new();

    public MainViewModel()
    {
        _services.OptimizationScoreChanged += score => OptimizationPercent = score;
        _services.NavigationRequested += GoTo;

        Sections =
        [
            new NavEntry { Title = "Painel", Glyph = "", Page = new DashboardViewModel(_services) },

            new NavEntry
            {
                Title = "Otimizacoes",
                Glyph = "",
                Page = new OptimizationsViewModel(_services)
            },

            new NavEntry
            {
                Title = "Jogos",
                Glyph = "",
                Page = new PlaceholderViewModel(
                    "Jogos",
                    "Presets de CS2, Fortnite e GTA V Enhanced escolhidos a partir do seu hardware.",
                    "Fase 3: edicao dos arquivos oficiais de configuracao, sempre com copia de seguranca.")
            },

            new NavEntry
            {
                Title = "Benchmark",
                Glyph = "",
                Page = new BenchmarkViewModel(_services.Benchmarks)
            },

            new NavEntry
            {
                Title = "Historico",
                Glyph = "",
                Page = new HistoryViewModel(_services)
            }
        ];

        Select(Sections[0]);
    }

    public IReadOnlyList<NavEntry> Sections { get; }

    [ObservableProperty]
    private ObservableObject? _currentPage;

    /// <summary>Nivel de otimizacao mostrado no anel da trilha lateral.</summary>
    [ObservableProperty]
    private double _optimizationPercent;

    public string VersionLabel { get; } =
        $"v{typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";

    [RelayCommand]
    private void Select(NavEntry entry)
    {
        foreach (var section in Sections)
        {
            section.IsSelected = ReferenceEquals(section, entry);
        }

        CurrentPage = entry.Page;

        if (entry.Page is INavigablePage page)
        {
            // Dispara e segue: cada tela mostra o proprio estado de carregamento.
            _ = LoadPageAsync(page);
        }
    }

    private void GoTo(string sectionTitle)
    {
        if (Sections.FirstOrDefault(s => s.Title.Equals(sectionTitle, StringComparison.OrdinalIgnoreCase)) is { } found)
        {
            Select(found);
        }
    }

    private static async Task LoadPageAsync(INavigablePage page)
    {
        try
        {
            await page.LoadAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error($"Falha ao abrir {page.GetType().Name}.", ex);
        }
    }
}
