using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;
using PhantonBoost.Hardware.Diagnostics;
using PhantonBoost.Hardware.Telemetry;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma aba do grafico de uso.</summary>
public sealed partial class UsageTab(string label, UsageKind kind) : ObservableObject
{
    public string Label { get; } = label;

    public UsageKind Kind { get; } = kind;

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// Primeira tela do painel: o que a maquina e, e o que esta custando FPS agora.
/// Diagnostico antes de qualquer botao de otimizar - e o que separa este produto
/// de um "limpador de PC" que aplica tudo as cegas.
/// </summary>
public sealed partial class DashboardViewModel(AppServices services) : ObservableObject, INavigablePage
{
    private readonly HealthScanner _scanner = new();
    private readonly UsageMonitor _usage = new(Gpu.NvidiaUsage.Read);

    private UsageKind _usageKind = UsageKind.Cpu;
    private bool _loaded;
    private bool _usageWired;

    /// <summary>Abrir a tela nao ressonda o hardware de novo; o botao Analisar de novo faz isso.</summary>
    public Task LoadAsync()
    {
        // As novidades correm ao lado da sondagem, nao atras dela: sao coisas
        // independentes, e esperar o hardware para mostrar texto seria desperdicio.
        _ = AtualizarNovidadesAsync();

        return _loaded ? Task.CompletedTask : ScanAsync(forceRefresh: false);
    }

    /// <summary>
    /// Troca a lista embutida pelo que o site publicou.
    /// <para>
    /// Uma vez por abertura. Novidade e coisa que muda em dias, nao em minutos, e
    /// perguntar a cada volta para a tela inicial so somaria trafego.
    /// </para>
    /// </summary>
    private async Task AtualizarNovidadesAsync()
    {
        if (_novidadesLidas)
        {
            return;
        }

        _novidadesLidas = true;

        var novidades = await NewsFeed.LatestAsync();

        News = novidades.Itens;
        SemServidor = !novidades.DoServidor;
    }

    /// <summary>
    /// A lista veio de dentro do programa, nao do site.
    /// <para>
    /// A tela precisa dizer isso. Sem conexao, o nome do perfil, a foto e as
    /// novidades falham juntos e em silencio - e o painel passa a parecer quebrado
    /// quando o problema esta na rede.
    /// </para>
    /// </summary>
    [ObservableProperty]
    private bool _semServidor;

    private bool _novidadesLidas;

    public ObservableCollection<Finding> Findings { get; } = [];

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string _cpuText = "-";

    [ObservableProperty]
    private string _cpuDetail = string.Empty;

    [ObservableProperty]
    private string _gpuText = "-";

    [ObservableProperty]
    private string _gpuDetail = string.Empty;

    [ObservableProperty]
    private string _ramText = "-";

    [ObservableProperty]
    private string _ramDetail = string.Empty;

    [ObservableProperty]
    private string _displayText = "-";

    [ObservableProperty]
    private string _displayDetail = string.Empty;

    [ObservableProperty]
    private string _storageText = "-";

    [ObservableProperty]
    private string _storageDetail = string.Empty;

    [ObservableProperty]
    private string _osText = "-";

    [ObservableProperty]
    private string _healthHeadline = "Analisando o sistema...";

    [ObservableProperty]
    private string _healthSubtitle = string.Empty;

    [ObservableProperty]
    private string _criticalLabel = "-";

    /// <summary>Quantas otimizacoes funcionam nesta maquina.</summary>
    [ObservableProperty]
    private string _catalogCount = "-";

    /// <summary>Quantas alteracoes o painel ja fez e ainda pode desfazer.</summary>
    [ObservableProperty]
    private string _revertibleCount = "0";

    /// <summary>
    /// Nome de quem assinou, usado so para cumprimentar.
    /// <para>
    /// Comeca com o usuario do Windows e troca quando o perfil da conta chega. O
    /// evento e assinado no construtor e nunca removido de proposito: este modelo vive
    /// enquanto a janela existir, e cancelar a inscricao no fim do processo nao muda
    /// nada - o que importaria seria vazar entre telas, e esta nao e descartada.
    /// </para>
    /// </summary>
    [ObservableProperty]
    private string _userName = Sessao.Perfil?.Name is { Length: > 0 } nome
        ? nome
        : Environment.UserName;

    // ---------- Uso do sistema ----------

    public IReadOnlyList<UsageTab> UsageTabs { get; } =
    [
        new("CPU", UsageKind.Cpu) { IsSelected = true },
        new("GPU", UsageKind.Gpu),
        new("RAM", UsageKind.Ram)
    ];

    /// <summary>Janela de leituras da aba escolhida, redesenhada a cada segundo.</summary>
    [ObservableProperty]
    private double[] _usageSeries = new double[UsageMonitor.Window];

    [ObservableProperty]
    private string _usageValue = "0%";

    [ObservableProperty]
    private string _usageTarget = "-";

    public string VersionLabel =>
        $"v{typeof(DashboardViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";

    /// <summary>
    /// Convite do servidor de suporte. Vazio ate existir; o botao avisa em vez de abrir
    /// uma pagina quebrada.
    /// </summary>
    private const string SupportUrl = "";

    // Enderecos dos canais oficiais. Vazio ate existirem; o botao avisa em vez de abrir
    // uma pagina quebrada. Trocar aqui e o unico passo para liga-los.
    public string DiscordUrl => string.Empty;

    public string YouTubeUrl => string.Empty;

    public string InstagramUrl => string.Empty;

    /// <summary>
    /// As novidades da tela inicial.
    /// <para>
    /// Comeca com a lista embutida e e trocada pelo que o site publicou assim que a
    /// resposta chega. Esperar a rede antes de desenhar deixaria a tela inicial com
    /// um buraco no lugar mais visivel do painel.
    /// </para>
    /// </summary>
    [ObservableProperty]
    private IReadOnlyList<NewsItem> _news = NewsFeed.Embutidas();

    [RelayCommand]
    private static void OpenLink(string? url)
    {
        // Os enderecos entram quando os canais existirem. Abrir link quebrado seria pior
        // do que dizer que ainda nao tem.
        if (string.IsNullOrWhiteSpace(url))
        {
            Inform("Em breve", "Este canal ainda nao foi criado.");
            return;
        }

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }

    private static void Inform(string title, string message) =>
        System.Windows.MessageBox.Show(message, title,
            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

    [RelayCommand]
    private void SelectUsage(UsageTab tab)
    {
        foreach (var outra in UsageTabs)
        {
            outra.IsSelected = ReferenceEquals(outra, tab);
        }

        _usageKind = tab.Kind;
        RefreshUsage();
        RefreshUsageTarget();
    }

    [RelayCommand]
    private void GoToHistory() => services.Navigate("Historico");

    [RelayCommand]
    private static void OpenSupport() => OpenLink(SupportUrl);

    [RelayCommand]
    private void GoToOptimizations() => services.Navigate("Otimizacoes");

    [RelayCommand]
    private void GoToBenchmark() => services.Navigate("Benchmark");

    [RelayCommand]
    private Task RefreshAsync() => ScanAsync(forceRefresh: true);

    private async Task ScanAsync(bool forceRefresh)
    {
        IsLoading = true;

        try
        {
            var (profile, engine) = await services.EnsureReadyAsync(forceRefresh);
            Fill(profile);

            Findings.Clear();
            foreach (var finding in _scanner.Scan(profile))
            {
                Findings.Add(finding);
            }

            var statuses = await engine.DetectAllAsync();
            CatalogCount = statuses.Count(x => x.IsAvailable).ToString();
            RevertibleCount = services.Store.LoadAll()
                .Where(x => !x.IsReverted)
                .Sum(x => x.ChangedValueCount)
                .ToString();

            UpdateHeadline();
            RefreshUsageTarget();
            WireUsage();
            _loaded = true;
            AppLog.Info($"Diagnostico concluido: {Findings.Count} achado(s).");
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao analisar o sistema.", ex);
            HealthHeadline = "Nao foi possivel analisar o sistema";
            HealthSubtitle = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void Fill(SystemProfile p)
    {
        CpuText = p.Cpu.Name;
        CpuDetail = $"{p.Cpu.PhysicalCores} nucleos / {p.Cpu.LogicalCores} threads"
                    + (p.Cpu.MaxClockMhz > 0 ? $"  -  {p.Cpu.MaxClockMhz / 1000.0:0.0} GHz" : string.Empty);

        var gpu = p.PrimaryGpu;
        GpuText = gpu?.Name ?? "Nenhuma GPU detectada";
        GpuDetail = gpu is null
            ? string.Empty
            : $"Driver {gpu.DriverVersion}"
              + (gpu.DriverDate is { } d ? $" de {d:MM/yyyy}" : string.Empty)
              + (gpu.VramBytes > 0 ? $"  -  {gpu.VramGb:0.#} GB de VRAM" : string.Empty);

        RamText = $"{p.Memory.TotalGb:0} GB {p.Memory.TypeLabel}";
        RamDetail = p.Memory.ConfiguredSpeedMhz > 0
            ? $"{p.Memory.Modules.Count} pente(s) a {p.Memory.ConfiguredSpeedMhz} MHz"
              + (p.Memory.XmpConfirmedDisabled ? $" (nominal {p.Memory.RatedSpeedMhz} MHz)" : string.Empty)
            : $"{p.Memory.Modules.Count} pente(s)";

        var display = p.PrimaryDisplay;
        DisplayText = display is null
            ? "Monitor nao identificado"
            : $"{display.Width}x{display.Height} @ {display.CurrentRefreshHz} Hz";
        DisplayDetail = display is null
            ? string.Empty
            : display.FriendlyName + (display.IsBelowMaxRefresh ? $"  -  suporta {display.MaxRefreshHz} Hz" : string.Empty);

        var systemDisk = p.Disks.FirstOrDefault(d => d.DriveLetters.Contains("C:", StringComparer.OrdinalIgnoreCase))
                         ?? p.Disks.FirstOrDefault();
        StorageText = systemDisk is null
            ? "Disco nao identificado"
            : systemDisk.Media switch
            {
                MediaKind.Ssd => "SSD",
                MediaKind.Scm => "SSD (memoria persistente)",
                MediaKind.Hdd => "HD mecanico",
                _ => "Tipo desconhecido"
            };
        StorageDetail = systemDisk is null ? string.Empty : $"{systemDisk.Model}  -  {systemDisk.SizeGb:0} GB";

        OsText = p.Os.FullVersion;
    }

    /// <summary>
    /// A leitura chega numa thread de temporizador, e propriedade observavel so pode ser
    /// tocada na thread da interface. Por isso o salto pelo despachante.
    /// </summary>
    private void WireUsage()
    {
        if (_usageWired)
        {
            return;
        }

        _usageWired = true;
        // BeginInvoke, e nao Invoke: Invoke bloqueia a thread do temporizador ate a
        // interface atender, e com a interface ocupada isso vira fila. Aqui a leitura e
        // entregue e a thread segue.
        _usage.Sampled += () => System.Windows.Application.Current?.Dispatcher
            .BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, RefreshUsage);
    }

    private void RefreshUsage()
    {
        UsageSeries = _usage.Series(_usageKind);
        UsageValue = $"{_usage.Latest(_usageKind):0}%";
    }

    private void RefreshUsageTarget()
    {
        if (services.Profile is not { } p)
        {
            return;
        }

        UsageTarget = _usageKind switch
        {
            UsageKind.Gpu => p.PrimaryGpu?.Name ?? "Placa de video",
            UsageKind.Ram => $"{p.Memory.TotalGb:0} GB {p.Memory.TypeLabel}",
            _ => p.Cpu.Name
        };
    }

    private void UpdateHeadline()
    {
        var critical = Findings.Count(f => f.Severity == FindingSeverity.Critical);
        var warnings = Findings.Count(f => f.Severity == FindingSeverity.Warning);

        if (critical == 0 && warnings == 0)
        {
            HealthHeadline = "Nenhum gargalo obvio encontrado";
            HealthSubtitle = "O hardware esta configurado como deveria. O ganho agora vem das "
                             + "otimizacoes do Windows e dos ajustes por jogo.";
            return;
        }

        HealthHeadline = critical > 0
            ? $"{critical} problema(s) custando FPS agora"
            : $"{warnings} ponto(s) de atencao";

        HealthSubtitle = critical > 0 && warnings > 0
            ? $"Mais {warnings} ponto(s) de atencao abaixo."
            : "Comece pelos itens do topo: sao os de maior impacto.";
    }
}
