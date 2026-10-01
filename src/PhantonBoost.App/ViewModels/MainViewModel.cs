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

    /// <summary>
    /// O Painel, guardado para receber o nome da conta quando ele chegar.
    /// <para>
    /// Ele cumprimenta pelo nome e nasce com o do Windows. Procura-lo em
    /// <see cref="Sections"/> na hora funcionaria, mas faria a atualizacao depender
    /// da ordem da lista.
    /// </para>
    /// </summary>
    private readonly DashboardViewModel _painel;
    public MainViewModel()
    {
        _services.NavigationRequested += GoTo;
        _painel = new DashboardViewModel(_services);

        Sections =
        [
            new NavEntry { Title = "Painel", Glyph = "", Page = _painel },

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

        // Dispara e segue: a janela ja abre com o nome do Windows e troca sozinha
        // quando a conta responde.
        _ = CarregarPerfilAsync();
    }

    public IReadOnlyList<NavEntry> Sections { get; }

    [ObservableProperty]
    private ObservableObject? _currentPage;

    /// <summary>
    /// Nome de quem assinou.
    /// <para>
    /// Comeca com o usuario do Windows e e trocado pelo nome da conta assim que o
    /// servidor responde. Abrir com o nome do Windows, e nao em branco, e o que evita
    /// a janela nascer sem identidade enquanto a rede nao volta - e e o que continua
    /// valendo quando ela nao volta.
    /// </para>
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UserInitials))]
    private string _userName = Environment.UserName;

    /// <summary>Iniciais do avatar. Aparecem enquanto nao ha foto, e quando ela falha.</summary>
    public string UserInitials => InitialsOf(UserName);

    /// <summary>A foto da conta, baixada do site. Nula quando a pessoa nao escolheu uma.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatar))]
    private System.Windows.Media.Imaging.BitmapImage? _avatar;

    public bool HasAvatar => Avatar is not null;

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

    /// <summary>
    /// Abre o perfil no site.
    /// <para>
    /// O app nao edita a conta de proposito: ele nunca viu um e-mail nem uma senha, e
    /// construir um formulario de perfil aqui exigiria dar a ele uma sessao de verdade
    /// - mais superficie, para fazer o que o navegador ja faz.
    /// </para>
    /// </summary>
    [RelayCommand]
    private void OpenProfile()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                new Uri(LicenseConfig.BaseAddress, "conta/perfil").ToString())
            {
                // Sem isto o Windows tentaria executar o endereco como programa.
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Nao consegui abrir o perfil no navegador: {ex.Message}");
        }
    }

    /// <summary>
    /// Troca o nome do Windows pelo da conta, quando o servidor responde.
    /// <para>
    /// Chamado na abertura, sem segurar nada. Falha nao aparece em lugar nenhum: a
    /// janela segue com o que ja tinha.
    /// </para>
    /// </summary>
    private async Task CarregarPerfilAsync()
    {
        var perfil = await Sessao.CarregarPerfilAsync();

        if (perfil is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(perfil.Name))
        {
            UserName = perfil.Name;
            _painel.UserName = perfil.Name;
        }

        if (!string.IsNullOrWhiteSpace(perfil.AvatarUrl))
        {
            Avatar = BaixarFoto(perfil.AvatarUrl);
        }
    }

    /// <summary>
    /// Baixa a foto para a memoria.
    /// <para>
    /// <c>CacheOption.OnLoad</c> e o que faz a imagem ser lida inteira na hora, em vez
    /// de o WPF segurar o fluxo aberto: sem isso a foto fica presa a conexao e some
    /// quando ela cai. <c>Freeze</c> permite que ela cruze para a thread da interface.
    /// </para>
    /// </summary>
    private static System.Windows.Media.Imaging.BitmapImage? BaixarFoto(string endereco)
    {
        try
        {
            var imagem = new System.Windows.Media.Imaging.BitmapImage();

            imagem.BeginInit();
            imagem.UriSource = new Uri(endereco);
            imagem.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            imagem.DecodePixelWidth = 96;
            imagem.EndInit();
            imagem.Freeze();

            return imagem;
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Nao consegui baixar a foto de perfil: {ex.Message}");

            return null;
        }
    }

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
