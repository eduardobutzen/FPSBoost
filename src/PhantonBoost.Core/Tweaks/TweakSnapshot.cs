namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Fotografia do estado do sistema imediatamente antes de uma otimizacao ser aplicada.
/// Gravado em disco antes da escrita, nunca depois: se o app morrer no meio da
/// aplicacao, o snapshot ja esta salvo e a reversao continua possivel.
/// </summary>
public sealed record TweakSnapshot
{
    public required string TweakId { get; init; }

    public required DateTimeOffset TakenAt { get; init; }

    /// <summary>Estado anterior de cada valor tocado por esta otimizacao.</summary>
    public required IReadOnlyList<RestoreEntry> Entries { get; init; }

    /// <summary>Se a reversao so tem efeito depois de reiniciar o Windows.</summary>
    public bool RequiresRebootToRevert { get; init; }

    public static TweakSnapshot For(string tweakId, params RestoreEntry[] entries) => new()
    {
        TweakId = tweakId,
        TakenAt = DateTimeOffset.Now,
        Entries = entries
    };

    public static TweakSnapshot For(string tweakId, IEnumerable<RestoreEntry> entries) => new()
    {
        TweakId = tweakId,
        TakenAt = DateTimeOffset.Now,
        Entries = entries.ToList()
    };

    /// <summary>Snapshot vazio: a otimizacao nao alterou nada (ja estava aplicada).</summary>
    public static TweakSnapshot Empty(string tweakId) => For(tweakId);
}
