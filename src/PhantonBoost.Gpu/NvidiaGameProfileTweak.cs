using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;

namespace PhantonBoost.Gpu;

/// <summary>
/// Perfil de driver NVIDIA de um jogo. Usa a API oficial do driver, a mesma do Painel de
/// Controle da NVIDIA: nenhuma leitura ou escrita na memoria do jogo, nenhuma injecao.
/// </summary>
public sealed class NvidiaGameProfileTweak(GameProfileSpec spec, SystemProfile profile) : TweakBase
{
    /// <summary>Liga o restaurador generico ao modulo de GPU. Chamado uma vez na abertura do app.</summary>
    public static void RegisterRestoreHandler() =>
        SnapshotRestorer.RegisterHandler(RestoreKind.NvidiaProfileSetting, NvidiaProfileAction.Restore);

    public override string Id => $"gpu.nvidia.{spec.GameName.ToLowerInvariant().Replace(' ', '-')}";

    public override string Name => $"Perfil de video para {spec.GameName}";

    public override string Description =>
        $"Ajusta o perfil do driver NVIDIA especifico de {spec.GameName}: "
        + string.Join("; ", spec.Settings.Select(s => s.Explanation.ToLowerInvariant())) + ". "
        + "E a mesma coisa que o Painel de Controle da NVIDIA faz, so que sem voce precisar "
        + "acertar cada opcao na mao.";

    public override string ExpectedGain =>
        "Menos atraso entre mouse e tela, e menos travadinha de shader";

    public override TweakCategory Category => TweakCategory.Gpu;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => spec.Tag;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (profile.PrimaryGpu?.Vendor != GpuVendor.Nvidia)
        {
            return Task.FromResult(CompatResult.No(
                "Perfis de driver por jogo so estao disponiveis para placas NVIDIA por enquanto. "
                + "Em placas AMD, use o AMD Software: Adrenalin Edition."));
        }

        return Task.FromResult(NvidiaProfileAction.IsAvailable()
            ? CompatResult.Ok
            : CompatResult.No("O driver NVIDIA nao respondeu. Verifique se ele esta instalado e atualizado."));
    }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default) =>
        Task.FromResult(NvidiaProfileAction.Detect(spec));

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        if (NvidiaProfileAction.Detect(spec) == TweakState.Applied)
        {
            return Task.FromResult(TweakSnapshot.Empty(Id));
        }

        return Task.FromResult(TweakSnapshot.For(Id, NvidiaProfileAction.Apply(spec)));
    }
}
