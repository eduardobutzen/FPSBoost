using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// O Windows desliga portas USB ociosas para poupar energia. Em desktop isso nao economiza
/// nada que importe, e e uma causa conhecida de mouse e teclado "sumindo" por um instante.
/// </summary>
public sealed class UsbSelectiveSuspendTweak : RegistryTweak
{
    public override string Id => "power.usb-selective-suspend";

    public override string Name => "Suspensao seletiva de USB desligada";

    public override string Description =>
        "Impede o Windows de cortar energia de portas USB ociosas, o que costuma causar "
        + "engasgos de mouse e teclado no meio da partida.";

    public override string ExpectedGain => "Sem FPS a mais; corrige travadas de periferico";

    public override TweakCategory Category => TweakCategory.Power;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override bool RequiresReboot => true;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Services\USB", "DisableSelectiveSuspend", 1)
    ];
}

/// <summary>
/// A hibernacao reserva em disco um arquivo do tamanho da memoria RAM. Em maquina de jogo,
/// que raramente hiberna, sao varios gigabytes parados.
/// </summary>
public sealed class HibernateTweak : RegistryTweak
{
    public override string Id => "power.hibernate";

    public override string Name => "Hibernacao desligada";

    public override string Description =>
        "Desativa a hibernacao e libera o arquivo que ela reserva em disco, do tamanho da "
        + "sua memoria RAM.";

    public override string ExpectedGain => "Libera varios GB em disco; nao muda FPS";

    public override TweakCategory Category => TweakCategory.Power;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override bool RequiresReboot => true;

    public override string? ConsentWarning =>
        "A opcao Hibernar some do menu de desligar. Suspender continua funcionando.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 0)
    ];
}

/// <summary>
/// A Inicializacao Rapida nao desliga o Windows de verdade: ele hiberna o nucleo e o
/// restaura no proximo boot. Driver de video atualizado costuma so valer depois de um
/// reinicio de verdade, e estado velho de driver vira engasgo dificil de diagnosticar.
/// </summary>
public sealed class FastStartupTweak : RegistryTweak
{
    public override string Id => "power.fast-startup";

    public override string Name => "Inicializacao Rapida desligada";

    public override string Description =>
        "Faz o Windows desligar por completo em vez de hibernar o nucleo, garantindo que "
        + "driver e servico subam limpos a cada boot.";

    public override string ExpectedGain => "Menos engasgo herdado de sessao anterior";

    public override TweakCategory Category => TweakCategory.Power;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override bool RequiresReboot => true;

    public override string? ConsentWarning =>
        "O PC vai demorar alguns segundos a mais para ligar.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0)
    ];
}
