using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;
using Microsoft.Win32;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Integridade de Memoria / VBS. O maior ganho isolado disponivel por software, e o unico
/// item do catalogo que troca desempenho por seguranca - por isso nunca entra sem
/// consentimento explicito.
/// </summary>
public sealed class VbsTweak : RegistryTweak
{
    public override string Id => "system.vbs-hvci";

    public override string Name => "Integridade de Memoria (VBS/HVCI) desligada";

    public override string Description =>
        "A Integridade de Memoria roda parte do Windows dentro de uma maquina virtual para "
        + "bloquear drivers maliciosos. Isso custa desempenho em todo jogo competitivo, e a "
        + "propria Microsoft reconhece a perda.";

    public override string ExpectedGain => "5 a 15% de FPS, e o maior ganho isolado do painel";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override bool RequiresReboot => true;

    public override string ConsentWarning =>
        "Isto reduz uma camada de protecao do Windows contra drivers maliciosos. Seu antivirus "
        + "e o resto do sistema continuam funcionando normalmente, e o painel reverte isso "
        + "quando voce quiser. Ainda assim, e uma troca real de seguranca por desempenho, e a "
        + "decisao precisa ser sua.\n\n"
        + "Atencao: a partir de 13 de outubro de 2026 a Microsoft volta a ligar a Integridade de "
        + "Memoria sozinha em maquinas compativeis. O painel avisa quando isso acontecer.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
            "Enabled", 0)
    ];

    /// <summary>
    /// Quem manda aqui e o estado real do recurso, nao so a chave de registro. O registro
    /// sozinho confunde tres situacoes: chave ausente com o recurso ligado por politica,
    /// chave ja zerada mas o recurso rodando ate o reinicio, e maquina onde o recurso nunca
    /// existiu. Errar em qualquer uma delas seria mentir sobre o item de maior impacto do painel.
    /// </summary>
    public override async Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var writtenByUs = await base.DetectAsync(ct) == TweakState.Applied;
        var running = DeviceGuardState.IsMemoryIntegrityRunning();

        return running switch
        {
            // Windows nao respondeu: resta acreditar no registro.
            null => writtenByUs ? TweakState.Applied : TweakState.NotApplied,

            // Ainda rodando. Se a chave ja esta zerada, falta apenas reiniciar.
            true => writtenByUs ? TweakState.Partial : TweakState.NotApplied,

            // Desligada de fato.
            false => TweakState.Applied
        };
    }

    /// <summary>
    /// Nao ha o que oferecer a quem ja esta com a Integridade de Memoria desligada por conta
    /// propria. Se foi o painel que desligou, o item continua listado para poder ser revertido.
    /// </summary>
    public override async Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (DeviceGuardState.IsMemoryIntegrityRunning() is not false)
        {
            return CompatResult.Ok;
        }

        return await base.DetectAsync(ct) == TweakState.Applied
            ? CompatResult.Ok
            : CompatResult.No("A Integridade de Memoria ja esta desligada nesta maquina.");
    }
}

/// <summary>Multiplane Overlay (MPO).</summary>
public sealed class MpoTweak : RegistryTweak
{
    public override string Id => "system.mpo";

    public override string Name => "Multiplane Overlay (MPO) desligado";

    public override string Description =>
        "O MPO e uma otimizacao de composicao do Windows que, em varias combinacoes de driver e "
        + "monitor, causa piscadas e travadinhas em vez de ajudar. Desligar e o conserto padrao "
        + "para esse sintoma.";

    public override string ExpectedGain =>
        "Nao aumenta FPS: resolve piscada e travadinha em quem sofre do problema";

    public override TweakCategory Category => TweakCategory.Display;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override bool RequiresReboot => true;

    public override string ConsentWarning =>
        "So ative se voce tem piscadas ou travadinhas, principalmente com mais de um monitor. "
        + "Em quem nao tem o problema, isso nao traz ganho e pode aumentar levemente o consumo "
        + "de GPU na area de trabalho.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5)
    ];
}

/// <summary>Limitador de rede para trafego multimidia.</summary>
public sealed class NetworkThrottlingTweak : RegistryTweak
{
    public override string Id => "network.throttling";

    public override string Name => "Limitador de rede do Windows desligado";

    public override string Description =>
        "O Windows limita pacotes de rede para reservar CPU a audio e video. Em jogo online isso "
        + "atrapalha mais do que ajuda, porque adiciona atraso ao trafego da partida.";

    public override string ExpectedGain => "Ganho pequeno e barato: alguns ms a menos de atraso";

    public override TweakCategory Category => TweakCategory.Network;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override bool RequiresReboot => true;

    public override string ConsentWarning =>
        "Em maquinas fracas, desligar o limitador pode causar pequenas falhas no audio quando a "
        + "rede esta muito carregada. E totalmente reversivel.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        // 0xFFFFFFFF desliga o limitador. Guardado como DWord sem sinal.
        new(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
            "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord),

        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
            "SystemResponsiveness", 0)
    ];
}
