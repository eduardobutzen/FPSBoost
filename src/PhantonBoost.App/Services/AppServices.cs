using PhantonBoost.Bench;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Hardware;
using PhantonBoost.Tweaks;

namespace PhantonBoost.App.Services;

/// <summary>
/// Estado compartilhado entre as telas. O retrato do hardware e lido uma vez e reaproveitado:
/// o catalogo de otimizacoes depende dele (SysMain so em SSD, HAGS so em Windows recente),
/// entao nao faz sentido cada tela sondar o sistema por conta propria.
/// </summary>
public sealed class AppServices
{
    private readonly SemaphoreSlim _gate = new(1, 1);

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

}
