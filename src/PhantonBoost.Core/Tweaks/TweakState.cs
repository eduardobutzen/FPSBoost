namespace PhantonBoost.Core.Tweaks;

public enum TweakState
{
    /// <summary>Otimizacao ja esta ativa no sistema.</summary>
    Applied,

    /// <summary>Otimizacao nao esta ativa.</summary>
    NotApplied,

    /// <summary>Parte dos valores esta aplicada (ex.: usuario mexeu na mao, ou Windows reverteu um deles).</summary>
    Partial,

    /// <summary>Nao foi possivel determinar.</summary>
    Unknown,

    /// <summary>Nao se aplica a este hardware/versao do Windows.</summary>
    NotSupported
}
