using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Native;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>Plano de energia de alto desempenho.</summary>
public sealed class PowerPlanTweak : TweakBase
{
    public override string Id => "power.high-performance";

    public override string Name => "Plano de energia de alto desempenho";

    public override string Description =>
        "No plano Equilibrado, o Windows rebaixa a frequencia do processador o tempo todo para "
        + "economizar energia, e demora para subir de volta quando a partida esquenta. "
        + "O painel ativa o Desempenho Maximo, ou o Alto Desempenho se aquele nao estiver disponivel.";

    public override string ExpectedGain =>
        "Base de tudo: sem isso as outras otimizacoes competem com o proprio Windows";

    public override TweakCategory Category => TweakCategory.Power;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override Task<TweakState> DetectAsync(CancellationToken ct = default) =>
        Task.FromResult(PowerPlanAction.Detect());

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        if (PowerPlanAction.Detect() == TweakState.Applied)
        {
            return Task.FromResult(TweakSnapshot.Empty(Id));
        }

        return Task.FromResult(TweakSnapshot.For(Id, PowerPlanAction.Apply()));
    }
}

/// <summary>Taxa de atualizacao maxima do monitor.</summary>
public sealed class MaxRefreshRateTweak : TweakBase
{
    public override string Id => "display.max-refresh";

    public override string Name => "Monitor na taxa maxima";

    public override string Description =>
        "Coloca cada monitor na maior taxa de atualizacao que ele suporta na resolucao atual. "
        + "Monitor de 144 Hz saindo de fabrica configurado em 60 Hz e um dos erros mais comuns "
        + "que existe, e um dos mais caros.";

    public override string ExpectedGain =>
        "A diferenca mais perceptivel de todas quando o monitor estava abaixo do maximo";

    public override TweakCategory Category => TweakCategory.Display;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default) =>
        Task.FromResult(DisplayInterop.Enumerate().Count > 0
            ? CompatResult.Ok
            : CompatResult.No("Nenhum monitor detectado."));

    public override Task<TweakState> DetectAsync(CancellationToken ct = default) =>
        Task.FromResult(DisplayAction.Detect());

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default) =>
        Task.FromResult(TweakSnapshot.For(Id, DisplayAction.Apply()));
}
