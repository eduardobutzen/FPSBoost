using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FPSBoost.App.Services;
using FPSBoost.Core.Engine;
using FPSBoost.Core.Infrastructure;
using FPSBoost.Core.Tweaks;
using FPSBoost.Hardware;
using FPSBoost.Hardware.Diagnostics;

namespace FPSBoost.App.ViewModels;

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
    private double _optimizationPercent;

    [ObservableProperty]
    private string _levelLabel = "-";

    [ObservableProperty]
    private string _appliedLabel = "-";

    [ObservableProperty]
    private string _criticalLabel = "-";

    /// <summary>Quantas otimizacoes o catalogo oferece nesta maquina.</summary>
    [ObservableProperty]
    private string _catalogLabel = "-";

    [ObservableProperty]
    private string _catalogDetail = string.Empty;

    /// <summary>Quantas alteracoes ja foram feitas e continuam reversiveis.</summary>
    [ObservableProperty]
    private string _revertibleLabel = "-";

    /// <summary>Nome de quem esta logado no Windows, usado so para cumprimentar.</summary>
    public string UserName => Environment.UserName;

    public string VersionLabel =>
        $"v{typeof(DashboardViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";

    /// <summary>
    /// Estado da assinatura. Fica "Nao ativa" ate a Fase 5 ligar o licenciamento de verdade -
    /// mostrar como ativa antes disso seria mentir para o proprio dono do produto.
    /// </summary>
    public string SubscriptionStatus => "Nao ativa";

    public IReadOnlyList<NewsItem> News { get; } = NewsFeed.Latest();

    public IReadOnlyList<TipItem> Tips { get; } = NewsFeed.Tips();

    [RelayCommand]
    private static void Activate() => Inform(
        "Assinatura",
        "O licenciamento entra na proxima fase do desenvolvimento. Quando estiver pronto, e "
        + "aqui que voce vai ativar a sua chave.");

    [RelayCommand]
    private static void About() => Inform(
        "Sobre o FPSBoost",
        "Painel de otimizacao para CS2, Fortnite e GTA V.\n\n"
        + "Nada e alterado sem que o estado anterior seja gravado antes, e tudo pode ser "
        + "desfeito na aba Historico.\n\n"
        + "O painel nao le nem escreve na memoria dos jogos e nao injeta nada neles, entao "
        + "convive com VAC, EAC e BattlEye.");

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
            var (profile, engine) = await services.EnsureReadyAsync(forceRefresh);
            Fill(profile);

            Findings.Clear();
            foreach (var finding in _scanner.Scan(profile))
            {
                Findings.Add(finding);
            }

            // O nivel sai da mesma deteccao que a tela de Otimizacoes usa, e nao de uma
            // conta separada: dois numeros diferentes para a mesma coisa confundiriam.
            // Precisa vir depois dos achados, porque o cartao de problemas conta a lista.
            var statuses = await engine.DetectAllAsync();
            services.UpdateScore(statuses);
            FillScore(statuses);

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

    private void FillScore(IReadOnlyList<TweakStatus> statuses)
    {
        var available = statuses.Where(s => s.IsAvailable).ToList();
        var applied = available.Count(s => s.State == TweakState.Applied);

        OptimizationPercent = services.OptimizationScore;
        LevelLabel = AppServices.LevelLabel(OptimizationPercent);
        AppliedLabel = $"{applied} de {available.Count} ativas";
        CriticalLabel = Findings.Count(f => f.Severity == FindingSeverity.Critical).ToString();

        CatalogLabel = statuses.Count.ToString();
        CatalogDetail = $"{available.Count} funcionam nesta maquina";

        // Numero honesto de "o que o painel ja mexeu": vem dos snapshots, nao de estimativa.
        var sessions = services.Store.LoadAll().Where(x => !x.IsReverted).ToList();
        RevertibleLabel = sessions.Sum(x => x.ChangedValueCount).ToString();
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
