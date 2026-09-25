using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;
using PhantonBoost.Hardware.Diagnostics;

namespace PhantonBoost.App.ViewModels;

/// <summary>
/// Primeira tela do painel: o que a maquina e, e o que esta custando FPS agora.
/// Diagnostico antes de qualquer botao de otimizar - e o que separa este produto
/// de um "limpador de PC" que aplica tudo as cegas.
/// </summary>
public sealed partial class DashboardViewModel(AppServices services) : ObservableObject, INavigablePage
{
    private readonly HealthScanner _scanner = new();

    private bool _loaded;

    /// <summary>Abrir a tela nao ressonda o hardware de novo; o botao Analisar de novo faz isso.</summary>
    public Task LoadAsync() => _loaded ? Task.CompletedTask : ScanAsync(forceRefresh: false);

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

    /// <summary>
    /// Quantidade de usuarios exibida na home.
    /// <para>
    /// Valor fixo ate existir servidor: nao ha de onde tirar essa contagem hoje. Quando
    /// houver, troque esta constante por uma chamada de rede com cache - o resto da tela
    /// nao muda. Mantido em um lugar so justamente para essa troca ser de uma linha.
    /// </para>
    /// </summary>
    private const int UserCount = 0;

    public string UsersLabel => UserCount.ToString("N0", new System.Globalization.CultureInfo("pt-BR"));

    /// <summary>Nome de quem esta logado no Windows, usado so para cumprimentar.</summary>
    public string UserName => Environment.UserName;

    public string VersionLabel =>
        $"v{typeof(DashboardViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";

    // Enderecos dos canais oficiais. Vazio ate existirem; o botao avisa em vez de abrir
    // uma pagina quebrada. Trocar aqui e o unico passo para liga-los.
    public string DiscordUrl => string.Empty;

    public string YouTubeUrl => string.Empty;

    public string InstagramUrl => string.Empty;

    public IReadOnlyList<NewsItem> News { get; } = NewsFeed.Latest();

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
            var (profile, _) = await services.EnsureReadyAsync(forceRefresh);
            Fill(profile);

            Findings.Clear();
            foreach (var finding in _scanner.Scan(profile))
            {
                Findings.Add(finding);
            }

            UpdateHeadline();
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
