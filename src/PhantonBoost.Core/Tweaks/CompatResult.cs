namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Resultado da checagem de compatibilidade de uma otimizacao com a maquina atual.
/// </summary>
/// <param name="IsCompatible">Se a otimizacao pode ser oferecida.</param>
/// <param name="Reason">Motivo legivel para o usuario quando incompativel. Ex.: "Sua GPU nao suporta HAGS".</param>
public sealed record CompatResult(bool IsCompatible, string? Reason = null)
{
    public static CompatResult Ok { get; } = new(true);

    public static CompatResult No(string reason) => new(false, reason);
}
