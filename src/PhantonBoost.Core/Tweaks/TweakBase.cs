using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Engine;

namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Base de toda otimizacao. Entrega de graca a reversao (pelo restaurador generico) e a
/// compatibilidade (compativel por padrao), para que cada otimizacao concreta fique
/// reduzida ao que de fato a distingue: o que ela mexe e por que.
/// </summary>
public abstract class TweakBase : ITweak
{
    public abstract string Id { get; }

    public abstract string Name { get; }

    public abstract string Description { get; }

    public abstract string ExpectedGain { get; }

    public abstract TweakCategory Category { get; }

    public abstract RiskLevel Risk { get; }

    public virtual GameTag Games => GameTag.General;

    public virtual bool RequiresReboot => false;

    public virtual string? ConsentWarning => null;

    public virtual Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default) =>
        Task.FromResult(CompatResult.Ok);

    public abstract Task<TweakState> DetectAsync(CancellationToken ct = default);

    public abstract Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default);

    public virtual Task RevertAsync(TweakSnapshot snapshot, CancellationToken ct = default)
    {
        SnapshotRestorer.Restore(snapshot);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Otimizacao que se resume a um conjunto de valores de registro. Cobre a maior parte do
/// catalogo do Windows, e por isso mantem cada caso concreto com poucas linhas.
/// </summary>
public abstract class RegistryTweak : TweakBase
{
    protected abstract IReadOnlyList<RegistryValueSpec> Values { get; }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default) =>
        Task.FromResult(RegistryAction.Detect(Values));

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        // Ja aplicada: nao gera snapshot, senao reaplicar por engano sobrescreveria o
        // estado original guardado na primeira vez.
        if (RegistryAction.Detect(Values) == TweakState.Applied)
        {
            return Task.FromResult(TweakSnapshot.Empty(Id));
        }

        var entries = RegistryAction.Apply(Values);

        return Task.FromResult(TweakSnapshot.For(Id, entries) with
        {
            RequiresRebootToRevert = RequiresReboot
        });
    }
}
