using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.ViewModels;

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
                Title = "Debloat",
                Glyph = "",
                Page = new DebloatViewModel()
            },

            new NavEntry
            {
                Title = "Jogos",
                Glyph = "",
                Page = new GamesViewModel(_services)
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
            },

            new NavEntry
            {
                Title = "Backup",
                Glyph = "",
                Page = new BackupViewModel()
            }
        ];

        Select(Sections[0]);
    }

    public IReadOnlyList<NavEntry> Sections { get; }

    [ObservableProperty]
    private ObservableObject? _currentPage;

    /// <summary>
    /// Nome de quem esta logado no Windows. Serve para o painel cumprimentar pelo nome
    /// sem pedir cadastro nenhum - quando houver conta de verdade, este e o campo que
    /// passa a vir do servidor.
    /// </summary>
    public string UserName { get; } = Environment.UserName;

    /// <summary>Iniciais mostradas no avatar enquanto nao existe foto de perfil.</summary>
    public string UserInitials { get; } = InitialsOf(Environment.UserName);

    /// <summary>Logotipo da trilha lateral. Nulo enquanto o arquivo nao for colocado.</summary>
    public System.Windows.Media.Imaging.BitmapImage? BrandLogo { get; } = GameIcons.Brand();

    public bool HasBrandLogo => BrandLogo is not null;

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

    /// <summary>Perfil ainda nao existe; o avatar ja fica no lugar certo esperando.</summary>
    [RelayCommand]
    private void OpenProfile() =>
        System.Windows.MessageBox.Show(
            "A conta do PhantonBoost chega junto com a assinatura. Por enquanto o painel usa o "
            + "usuario do Windows so para te chamar pelo nome.",
            "Perfil",
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Information);

    private static string InitialsOf(string name)
    {
        var parts = name.Split([' ', '.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);

        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
        };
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
