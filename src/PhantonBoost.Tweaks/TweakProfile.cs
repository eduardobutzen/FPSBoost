using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks;

/// <summary>
/// Conjunto pronto de otimizacoes. A selecao e por regra, nao por lista fixa de identificadores:
/// assim uma otimizacao nova entra no perfil certo pelo proprio nivel de risco, sem alguem
/// precisar lembrar de atualizar tres listas.
/// </summary>
public sealed record TweakProfile(
    string Name,
    string Tagline,
    string Description,
    Func<ITweak, bool> Includes)
{
    /// <summary>
    /// Otimizacoes que nao entram em nenhum perfil automatico porque so valem para quem tem
    /// o sintoma especifico. Continuam disponiveis para ativacao individual.
    /// </summary>
    private static readonly HashSet<string> SymptomSpecific = new(StringComparer.OrdinalIgnoreCase)
    {
        "system.mpo"
    };

    public static TweakProfile Safe { get; } = new(
        Name: "Seguro",
        Tagline: "Sem contrapartida nenhuma",
        Description: "Só o que é totalmente reversível e não mexe em segurança nem desliga serviço "
                     + "algum. É o ponto de partida recomendado.",
        Includes: t => t.Risk == RiskLevel.Safe);

    public static TweakProfile Competitive { get; } = new(
        Name: "Competitivo",
        Tagline: "Tudo do Seguro, mais o que sobra de segundo plano",
        Description: "Acrescenta a desativação de telemetria, do limitador de rede e do SysMain. "
                     + "Nada aqui mexe na segurança do Windows.",
        Includes: t => t.Risk == RiskLevel.Safe || t.Id is
            "network.throttling" or "services.sysmain" or "services.diagtrack");

    public static TweakProfile Maximum { get; } = new(
        Name: "Máximo",
        Tagline: "Inclui a troca de segurança por desempenho",
        Description: "Tudo do Competitivo mais a Integridade de Memória desligada e os serviços do "
                     + "Xbox desativados. Cada um desses pede sua confirmação antes de ser aplicado.",
        Includes: t => (t.Risk is RiskLevel.Safe or RiskLevel.Advanced) && !SymptomSpecific.Contains(t.Id));

    public static IReadOnlyList<TweakProfile> All { get; } = [Safe, Competitive, Maximum];

    public IReadOnlyList<ITweak> SelectFrom(IEnumerable<ITweak> catalog) =>
        catalog.Where(Includes).ToList();
}
