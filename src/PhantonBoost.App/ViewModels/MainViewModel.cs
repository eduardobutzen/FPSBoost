using System.IO;
using System.Net.Http;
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
        _ = ProcurarAtualizacaoAsync();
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

    // ------------------------------------------------------------- atualizacao

    /// <summary>
    /// A versao nova, quando ha uma. Nula o tempo todo em que nao ha - e o que faz o
    /// botao aparecer e sumir.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemAtualizacao))]
    [NotifyPropertyChangedFor(nameof(AtualizacaoTitulo))]
    [NotifyPropertyChangedFor(nameof(AtualizacaoTopicos))]
    private AtualizacaoDisponivel? _atualizacao;

    public bool TemAtualizacao => Atualizacao is not null;

    public string AtualizacaoTitulo => $"Versao {Atualizacao?.Versao} disponivel";

    /// <summary>O que mudou, para a dica que abre ao passar o mouse.</summary>
    public string AtualizacaoTopicos =>
        Atualizacao is null ? "" : string.Join("\n", Atualizacao.Topicos.Select(t => $"- {t}"));

    /// <summary>Verdadeiro durante o download. Troca o botao pela barra de progresso.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NaoEstaAtualizando))]
    private bool _atualizando;

    public bool NaoEstaAtualizando => !Atualizando;

    [ObservableProperty]
    private int _progressoDaAtualizacao;

    /// <summary>Erro do download, mostrado no lugar da barra. Nulo quando nao houve.</summary>
    [ObservableProperty]
    private string? _erroDaAtualizacao;

    /// <summary>
    /// Procura uma versao nova sem segurar a abertura.
    /// <para>
    /// Roda uma vez, na abertura. Nao fica perguntando de tempos em tempos de
    /// proposito: quem deixa o painel aberto por horas nao ganha nada com um botao que
    /// nasce sozinho no meio do uso, e quem fecha e abre - que e como este programa e
    /// usado - ja veria do mesmo jeito.
    /// </para>
    /// </summary>
    private async Task ProcurarAtualizacaoAsync()
    {
        Atualizacao = await Atualizador.ProcurarAsync();
    }

    /// <summary>
    /// Baixa e reinicia no novo. Em caso de sucesso nao volta: o processo e trocado.
    /// </summary>
    [RelayCommand]
    private async Task AtualizarAsync()
    {
        if (Atualizacao is null || Atualizando)
        {
            return;
        }

        Atualizando = true;
        ErroDaAtualizacao = null;
        ProgressoDaAtualizacao = 0;

        // O Velopack relata o progresso de dentro do download, fora da thread da
        // interface. Sem o Post, atribuir aqui lancaria.
        var tela = System.Threading.SynchronizationContext.Current;

        var falha = await Atualizador.AplicarAsync(
            Atualizacao,
            pct => tela?.Post(_ => ProgressoDaAtualizacao = pct, null));

        // So chega aqui se deu errado - no caminho feliz o programa ja reiniciou.
        Atualizando = false;
        ErroDaAtualizacao = falha is null
            ? null
            : "Nao consegui atualizar agora. Tente de novo, ou baixe pelo site.";
    }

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
            Avatar = await BaixarFotoAsync(perfil.AvatarUrl);
        }
    }

    /// <summary>
    /// Baixa a foto e monta a imagem a partir dos bytes.
    /// <para>
    /// A forma obvia - <c>UriSource</c> apontando para o endereco - <b>nao funciona</b>
    /// aqui, e foi assim que a foto nao apareceu na 1.0.3. Com um endereco remoto o
    /// WPF baixa em segundo plano: <c>EndInit</c> volta na hora, com a imagem ainda
    /// vazia, e o <c>Freeze</c> seguinte congela o nada ou lanca. O nome aparecia e a
    /// foto nao, sem erro nenhum.
    /// </para>
    /// <para>
    /// Buscando os bytes antes, <c>StreamSource</c> decodifica na mesma hora e a
    /// imagem ja nasce pronta para congelar - que e o que permite cruzar da thread de
    /// rede para a da interface.
    /// </para>
    /// </summary>
    private static async Task<System.Windows.Media.Imaging.BitmapImage?> BaixarFotoAsync(
        string endereco)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

            var bytes = await http.GetByteArrayAsync(endereco);

            using var memoria = new MemoryStream(bytes);

            var imagem = new System.Windows.Media.Imaging.BitmapImage();

            imagem.BeginInit();
            imagem.StreamSource = memoria;
            // Le tudo agora: sem isto a imagem ficaria presa ao fluxo, que este metodo
            // descarta ao sair.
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
