using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Engine;

/// <summary>
/// Uma aplicacao de otimizacoes, do jeito que o usuario a enxerga: "no dia tal apliquei o
/// perfil Competitivo". Agrupar os snapshots assim e o que permite um botao unico de
/// desfazer tudo aquilo, em vez de obrigar a reverter item por item.
/// </summary>
public sealed record ApplySession
{
    public required string Id { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required string ProfileName { get; init; }

    public required IReadOnlyList<TweakSnapshot> Snapshots { get; init; }

    /// <summary>Se o Windows aceitou criar um ponto de restauracao antes desta aplicacao.</summary>
    public bool RestorePointCreated { get; init; }

    /// <summary>Motivo, quando o ponto de restauracao nao pode ser criado.</summary>
    public string? RestorePointNote { get; init; }

    public bool RequiresReboot { get; init; }

    /// <summary>Preenchido quando a sessao ja foi desfeita.</summary>
    public DateTimeOffset? RevertedAt { get; init; }

    public bool IsReverted => RevertedAt is not null;

    /// <summary>Quantidade de valores do sistema efetivamente alterados nesta sessao.</summary>
    public int ChangedValueCount => Snapshots.Sum(s => s.Entries.Count);

    public static string NewId() => DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss-fff");
}
