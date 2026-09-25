namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Contrato de toda otimizacao do painel. Simetrico por construcao: nada e aplicado
/// sem que <see cref="ApplyAsync"/> devolva o estado anterior necessario para desfazer.
/// </summary>
public interface ITweak
{
    /// <summary>Identificador estavel, usado em snapshots e perfis. Ex.: "system.hags".</summary>
    string Id { get; }

    /// <summary>Nome curto exibido na UI.</summary>
    string Name { get; }

    /// <summary>Explicacao honesta do que faz e por que ajuda.</summary>
    string Description { get; }

    /// <summary>Ganho esperado, em linguagem de usuario. Ex.: "5 a 15% de FPS".</summary>
    string ExpectedGain { get; }

    TweakCategory Category { get; }

    /// <summary>
    /// Para quais jogos esta otimizacao vale. O padrao e geral: ajuste de Windows ajuda
    /// em tudo. Otimizacoes de arquivo de configuracao de um jogo marcam so aquele jogo.
    /// </summary>
    GameTag Games => GameTag.General;

    RiskLevel Risk { get; }

    /// <summary>Se o efeito so aparece depois de reiniciar o Windows.</summary>
    bool RequiresReboot { get; }

    /// <summary>
    /// Aviso obrigatorio mostrado antes de aplicar. Preenchido para <see cref="RiskLevel.Advanced"/>,
    /// explicando o trade-off em portugues claro.
    /// </summary>
    string? ConsentWarning => null;

    /// <summary>Checa se a otimizacao faz sentido nesta maquina (GPU, build do Windows, tipo de disco).</summary>
    Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default);

    /// <summary>Le o estado atual do sistema sem alterar nada.</summary>
    Task<TweakState> DetectAsync(CancellationToken ct = default);

    /// <summary>
    /// Aplica a otimizacao e devolve o snapshot do estado anterior.
    /// Implementacoes devem ser idempotentes: aplicar duas vezes nao pode corromper o snapshot original.
    /// </summary>
    Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default);

    /// <summary>
    /// Desfaz a otimizacao. A implementacao padrao replica o snapshot pelo restaurador generico;
    /// so sobrescreva quando a reversao exigir logica propria.
    /// </summary>
    Task RevertAsync(TweakSnapshot snapshot, CancellationToken ct = default);
}
