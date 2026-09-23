using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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
    public MainViewModel()
    {
        Sections =
        [
            new NavEntry { Title = "Painel", Glyph = "", Page = Dashboard },

            new NavEntry
            {
                Title = "Otimizacoes",
                Glyph = "",
                Page = new PlaceholderViewModel(
                    "Otimizacoes",
                    "Catalogo de ajustes do Windows, com perfil Seguro e perfil Avancado.",
                    "Fase 1: motor de otimizacoes com snapshot e reversao de tudo que for tocado.")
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
                Page = new PlaceholderViewModel(
                    "Benchmark",
                    "Medicao de FPS medio, 1% low e frametime antes e depois de otimizar.",
                    "Fase 4: captura via PresentMon, que le eventos do Windows e nao injeta nada no jogo.")
            },

            new NavEntry
            {
                Title = "Historico",
                Glyph = "",
                Page = new PlaceholderViewModel(
                    "Historico",
                    "Tudo que o painel ja alterou na sua maquina, com botao de reverter.",
                    "Fase 1: lista de snapshots com reversao individual ou total.")
            }
        ];

        Select(Sections[0]);
    }

    public DashboardViewModel Dashboard { get; } = new();

    public IReadOnlyList<NavEntry> Sections { get; }

    [ObservableProperty]
    private ObservableObject? _currentPage;

    [RelayCommand]
    private void Select(NavEntry entry)
    {
        foreach (var section in Sections)
        {
            section.IsSelected = ReferenceEquals(section, entry);
        }

        CurrentPage = entry.Page;
    }
}
