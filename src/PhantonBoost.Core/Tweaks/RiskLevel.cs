namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Nivel de risco de uma otimizacao. Define em qual perfil ela pode entrar e
/// se exige consentimento explicito do usuario antes de ser aplicada.
/// </summary>
public enum RiskLevel
{
    /// <summary>Totalmente reversivel, sem implicacao de seguranca ou estabilidade.</summary>
    Safe,

    /// <summary>Reversivel, mas com trade-off real (seguranca, servico desligado). Exige consentimento.</summary>
    Advanced,

    /// <summary>Ganho nao comprovado no hardware do usuario. So aplica se o benchmark provar.</summary>
    Experimental
}
