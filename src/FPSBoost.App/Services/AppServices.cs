using FPSBoost.Bench;
using FPSBoost.Core.Engine;
using FPSBoost.Core.Infrastructure;
using FPSBoost.Core.Tweaks;
using FPSBoost.Hardware;
using FPSBoost.Tweaks;

namespace FPSBoost.App.Services;

/// <summary>
/// Estado compartilhado entre as telas. O retrato do hardware e lido uma vez e reaproveitado:
/// o catalogo de otimizacoes depende dele (SysMain so em SSD, HAGS so em Windows recente),
/// entao nao faz sentido cada tela sondar o sistema por conta propria.
/// </summary>
public sealed class AppServices
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Avisa a moldura quando o nivel de otimizacao muda, para o anel acompanhar.</summary>
    public event Action<double>? OptimizationScoreChanged;

    /// <summary>
    /// Pedido de troca de tela feito de dentro de uma tela. Os botoes do banner precisam
    /// levar o usuario para Otimizacoes e Benchmark sem que o Painel conheca a navegacao.
    /// </summary>
    public event Action<string>? NavigationRequested;

    public void Navigate(string sectionTitle) => NavigationRequested?.Invoke(sectionTitle);

    public SnapshotStore Store { get; } = new();

    public BenchmarkService Benchmarks { get; } = new();

    public SystemProfile? Profile { get; private set; }

    public TweakEngine? Engine { get; private set; }

    /// <summary>Quanto do que o painel oferece ja esta ativo, de 0 a 100.</summary>
    public double OptimizationScore { get; private set; }

    /// <summary>
    /// Garante que hardware e catalogo estejam prontos. Chamadas simultaneas de telas
    /// diferentes compartilham a mesma sondagem em vez de dispararem varias.
    /// </summary>
    public async Task<(SystemProfile Profile, TweakEngine Engine)> EnsureReadyAsync(
        bool forceRefresh = false,
        CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);

        try
        {
            if (forceRefresh || Profile is null || Engine is null)
            {
                Profile = await new SystemProbe().ProbeAsync(ct);
                Engine = new TweakEngine(TweakCatalog.Build(Profile), Store);

                AppLog.Info($"Catalogo montado com {Engine.Catalog.Count} otimizacoes.");
            }

            return (Profile, Engine);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Recalcula o nivel a partir de uma deteccao ja feita. Quem detectou passa o resultado
    /// em vez de o painel sondar o sistema de novo so para atualizar um numero.
    /// </summary>
    public void UpdateScore(IEnumerable<TweakStatus> statuses)
    {
        var available = statuses.Where(s => s.IsAvailable).ToList();

        if (available.Count == 0)
        {
            return;
        }

        // Parcial vale meio ponto: a otimizacao esta no meio do caminho, e fingir que nao
        // conta seria tao errado quanto contar inteiro.
        var points = available.Sum(s => s.State switch
        {
            TweakState.Applied => 1.0,
            TweakState.Partial => 0.5,
            _ => 0.0
        });

        OptimizationScore = points / available.Count * 100.0;
        OptimizationScoreChanged?.Invoke(OptimizationScore);
    }

    /// <summary>Rotulo do nivel, para acompanhar o numero com uma palavra.</summary>
    public static string LevelLabel(double score) => score switch
    {
        < 25 => "Nao otimizado",
        < 50 => "Basico",
        < 75 => "Intermediario",
        < 95 => "Avancado",
        _ => "Maximo"
    };
}
