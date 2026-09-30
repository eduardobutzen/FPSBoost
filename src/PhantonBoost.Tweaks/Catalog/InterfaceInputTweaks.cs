using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Animacoes de minimizar, maximizar e abrir janela. Custam pouco, mas custam GPU, e
/// atrasam voltar para o jogo depois de alternar de janela.
/// </summary>
public sealed class WindowAnimationsTweak : RegistryTweak
{
    public override string Id => "ui.window-animations";

    public override string Name => "Animacoes de janela desligadas";

    public override string Description =>
        "Tira a animacao de abrir, minimizar e maximizar janelas, deixando a troca entre "
        + "jogo e area de trabalho instantanea.";

    public override string ExpectedGain => "Alternar de janela sem espera";

    public override TweakCategory Category => TweakCategory.Interface;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Text(RegistryHive.CurrentUser,
            @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0")
    ];
}

/// <summary>
/// Notificacao que aparece em tela cheia pode tirar o foco do jogo, e em alguns titulos
/// derruba para a area de trabalho.
/// </summary>
public sealed class ToastNotificationsTweak : RegistryTweak
{
    public override string Id => "ui.notifications";

    public override string Name => "Notificacoes em tela desligadas";

    public override string Description =>
        "Para de exibir os avisos que saltam no canto da tela e que, em alguns jogos, "
        + "tiram o foco da janela no meio da partida.";

    public override string ExpectedGain => "Sem interrupcao no meio da partida";

    public override TweakCategory Category => TweakCategory.Interface;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override string? ConsentWarning =>
        "Voce deixa de ver avisos de qualquer programa, inclusive mensagens e alertas de "
        + "seguranca. A central de notificacoes continua guardando o historico.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", 0)
    ];
}

/// <summary>
/// Atraso ate a primeira repeticao de tecla e velocidade das seguintes. No padrao, o
/// Windows espera quase meio segundo.
/// </summary>
public sealed class KeyboardResponseTweak : RegistryTweak
{
    public override string Id => "input.keyboard-response";

    public override string Name => "Teclado na resposta mais rapida";

    public override string Description =>
        "Tira o atraso ate a tecla comecar a repetir e coloca a repeticao na velocidade "
        + "maxima que o Windows permite.";

    public override string ExpectedGain => "Resposta imediata em jogo e em digitacao";

    public override TweakCategory Category => TweakCategory.Input;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Keyboard", "KeyboardDelay", "0"),
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Keyboard", "KeyboardSpeed", "31")
    ];
}

/// <summary>
/// Segurar Shift cinco vezes abre a janela de Teclas de Aderencia. Em jogo que usa Shift
/// para correr, isso rouba o foco no pior momento possivel.
/// </summary>
public sealed class StickyKeysTweak : RegistryTweak
{
    public override string Id => "input.sticky-keys";

    public override string Name => "Atalhos de acessibilidade desligados";

    public override string Description =>
        "Impede que apertar Shift varias vezes ou segurar teclas abra as janelas de "
        + "Teclas de Aderencia e de Filtragem no meio do jogo.";

    public override string ExpectedGain => "Sem janela roubando o foco durante a partida";

    public override TweakCategory Category => TweakCategory.Input;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override string? ConsentWarning =>
        "Se voce usa esses recursos de acessibilidade, nao aplique: eles deixam de ser "
        + "oferecidos pelos atalhos de teclado.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        // O valor e uma mascara de bits guardada como texto; 506, 122 e 58 sao os
        // estados "recurso disponivel, mas sem atalho de teclado".
        RegistryValueSpec.Text(RegistryHive.CurrentUser,
            @"Control Panel\Accessibility\StickyKeys", "Flags", "506"),
        RegistryValueSpec.Text(RegistryHive.CurrentUser,
            @"Control Panel\Accessibility\Keyboard Response", "Flags", "122"),
        RegistryValueSpec.Text(RegistryHive.CurrentUser,
            @"Control Panel\Accessibility\ToggleKeys", "Flags", "58")
    ];
}

/// <summary>
/// O Windows espera dez segundos antes de soltar os programas de inicializacao, para a
/// area de trabalho aparecer primeiro.
/// </summary>
public sealed class StartupDelayTweak : RegistryTweak
{
    public override string Id => "startup.delay";

    public override string Name => "Atraso dos programas de inicializacao removido";

    public override string Description =>
        "Tira a espera de dez segundos que o Windows impoe antes de abrir os programas "
        + "de inicializacao.";

    public override string ExpectedGain => "Maquina pronta para uso mais cedo";

    public override TweakCategory Category => TweakCategory.Startup;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0)
    ];
}

/// <summary>
/// O Edge deixa processos carregados depois de fechado, para abrir mais rapido da
/// proxima vez. Sao processos ocupando memoria enquanto voce joga.
/// </summary>
public sealed class EdgeStartupBoostTweak : RegistryTweak
{
    public override string Id => "startup.edge-boost";

    public override string Name => "Edge residente em segundo plano desligado";

    public override string Description =>
        "Impede o Edge de manter processos carregados depois de fechado e de continuar "
        + "rodando em segundo plano.";

    public override string ExpectedGain => "Memoria e CPU livres depois de fechar o navegador";

    public override TweakCategory Category => TweakCategory.Startup;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", 0),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0)
    ];
}
