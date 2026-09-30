using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// O agendador multimidia guarda 20% da CPU para tarefas de baixa prioridade. Em maquina
/// dedicada a jogo essa reserva trabalha contra o jogo.
/// </summary>
public sealed class SystemResponsivenessTweak : RegistryTweak
{
    public override string Id => "system.responsiveness";

    public override string Name => "Reserva de CPU para tarefas de fundo";

    public override string Description =>
        "Libera a fatia de processador que o Windows guarda para tarefas de segundo plano, "
        + "deixando-a disponivel para o jogo em primeiro plano.";

    public override string ExpectedGain => "Frametime mais estavel em cenario CPU-bound";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile",
            "SystemResponsiveness", 0)
    ];
}

/// <summary>
/// O Windows tem um perfil de agendamento chamado "Games" que os jogos declaram usar. Os
/// valores padrao sao conservadores; estes sao os que a propria Microsoft documenta como
/// prioridade alta.
/// </summary>
public sealed class GamesTaskPriorityTweak : RegistryTweak
{
    public override string Id => "system.games-task";

    public override string Name => "Prioridade alta para o perfil de jogos";

    public override string Description =>
        "Eleva a prioridade de CPU, GPU e disco do perfil de agendamento que os jogos "
        + "declaram ao Windows.";

    public override string ExpectedGain => "Menos disputa com processos de fundo";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    private const string Perfil =
        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine, Perfil, "GPU Priority", 8),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine, Perfil, "Priority", 6),
        RegistryValueSpec.Text(RegistryHive.LocalMachine, Perfil, "Scheduling Category", "High"),
        RegistryValueSpec.Text(RegistryHive.LocalMachine, Perfil, "SFIO Priority", "High")
    ];
}

/// <summary>
/// Quanto tempo de CPU a janela em primeiro plano ganha a mais que as de fundo. 26 e o
/// valor de "programas" com fatia curta, que favorece quem esta em foco.
/// </summary>
public sealed class ForegroundBoostTweak : RegistryTweak
{
    public override string Id => "system.foreground-boost";

    public override string Name => "Prioridade para a janela em foco";

    public override string Description =>
        "Faz o Windows dar mais tempo de processador ao programa em primeiro plano, que "
        + "durante o jogo e o proprio jogo.";

    public override string ExpectedGain => "Ganho pequeno e consistente em CPU disputada";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 26)
    ];
}

/// <summary>
/// Em tela cheia o Windows moderno usa uma janela sem bordas por baixo dos panos, o que
/// adiciona uma passagem pelo compositor. Estes valores devolvem o modo exclusivo, com
/// menos latencia de apresentacao.
/// </summary>
public sealed class FullscreenExclusiveTweak : RegistryTweak
{
    public override string Id => "system.fullscreen-exclusive";

    public override string Name => "Tela cheia exclusiva em vez de otimizada";

    public override string Description =>
        "Devolve o modo de tela cheia exclusivo, tirando o compositor do Windows do "
        + "caminho entre o jogo e o monitor.";

    public override string ExpectedGain => "Alguns ms a menos de latencia de apresentacao";

    public override TweakCategory Category => TweakCategory.Display;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override string? ConsentWarning =>
        "Alternar entre jogo e area de trabalho pode ficar mais lento, e sobreposicoes "
        + "como a do Discord podem parar de aparecer em tela cheia.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"System\GameConfigStore", "GameDVR_FSEBehaviorMode", 2),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"System\GameConfigStore", "GameDVR_HonorUserFSEBehaviorMode", 1),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"System\GameConfigStore", "GameDVR_DXGIHonorFSEWindowsCompatible", 1)
    ];
}

/// <summary>
/// O relatorio de erros junta despejo de memoria e manda para a Microsoft. Num travamento
/// de jogo isso trava a maquina por mais tempo do que o proprio travamento.
/// </summary>
public sealed class ErrorReportingTweak : RegistryTweak
{
    public override string Id => "system.error-reporting";

    public override string Name => "Relatorio de erros do Windows desligado";

    public override string Description =>
        "Impede o Windows de coletar e enviar despejo de memoria quando um programa "
        + "trava, o que deixa a maquina presa enquanto acontece.";

    public override string ExpectedGain => "Recuperacao mais rapida depois de um travamento";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1)
    ];
}

/// <summary>
/// Assistencia Remota permite que alguem peca controle da sua maquina. Praticamente
/// ninguem usa, e desligar fecha uma porta a toa aberta.
/// </summary>
public sealed class RemoteAssistanceTweak : RegistryTweak
{
    public override string Id => "system.remote-assistance";

    public override string Name => "Assistencia Remota desligada";

    public override string Description =>
        "Fecha o canal de Assistencia Remota do Windows, que fica habilitado por padrao "
        + "mesmo sem nunca ter sido usado.";

    public override string ExpectedGain => "Sem ganho de FPS; fecha uma porta desnecessaria";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0)
    ];
}
