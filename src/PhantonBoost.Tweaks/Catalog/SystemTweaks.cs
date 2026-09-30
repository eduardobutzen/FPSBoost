using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;
using Microsoft.Win32;

namespace PhantonBoost.Tweaks.Catalog;

// Nota sobre HKCU: o painel roda elevado pelo mesmo usuario que abriu o app, entao HKCU
// aponta para a colmeia certa. Se um dia o app virar servico, isso precisa ser revisto.

/// <summary>Modo Jogo do Windows.</summary>
public sealed class GameModeTweak : RegistryTweak
{
    public override string Id => "system.game-mode";

    public override string Name => "Modo Jogo do Windows";

    public override string Description =>
        "Faz o Windows priorizar o jogo em primeiro plano e segurar atualizacoes e reinicios "
        + "enquanto voce esta jogando.";

    public override string ExpectedGain => "Frametime mais estavel, cerca de 12% menos variacao";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1)
    ];
}

/// <summary>Gravacao em segundo plano da Xbox Game Bar.</summary>
public sealed class GameDvrTweak : RegistryTweak
{
    public override string Id => "system.game-dvr";

    public override string Name => "Gravacao em segundo plano desligada";

    public override string Description =>
        "A Xbox Game Bar grava os ultimos minutos de jogo o tempo todo, mesmo quando voce nunca "
        + "salva nada. Isso consome CPU e disco durante a partida.";

    public override string ExpectedGain => "2 a 5% de FPS, mais em processador modesto";

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0)
    ];
}

/// <summary>Agendamento de GPU acelerado por hardware (HAGS).</summary>
public sealed class HagsTweak(SystemProfile profile) : RegistryTweak
{
    public override string Id => "system.hags";

    public override string Name => "Agendamento de GPU por hardware (HAGS)";

    public override string Description =>
        "Deixa a propria placa de video gerenciar a fila de trabalho, em vez do Windows. "
        + "Reduz a latencia entre o clique e o que aparece na tela.";

    public override string ExpectedGain => "1 a 5 ms de latencia a menos quando a GPU e o gargalo";

    public override TweakCategory Category => TweakCategory.Gpu;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override bool RequiresReboot => true;

    /// <summary>
    /// Exige Windows 10 2004 em diante. Placas que nao suportam simplesmente ignoram o valor,
    /// entao nao ha risco em oferecer - o que nao da e prometer ganho a quem nao vai ter.
    /// </summary>
    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (profile.Os.BuildNumber < 19041)
        {
            return Task.FromResult(CompatResult.No(
                "Requer Windows 10 versao 2004 (build 19041) ou mais novo."));
        }

        if (profile.PrimaryGpu?.Vendor is not (GpuVendor.Nvidia or GpuVendor.Amd or GpuVendor.Intel))
        {
            return Task.FromResult(CompatResult.No("Placa de video nao identificada."));
        }

        return Task.FromResult(CompatResult.Ok);
    }

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2)
    ];
}

/// <summary>Aceleracao do ponteiro do mouse.</summary>
public sealed class MouseAccelerationTweak : RegistryTweak
{
    public override string Id => "system.mouse-acceleration";

    public override string Name => "Aceleracao do mouse desligada";

    public override string Description =>
        "Com aceleracao ligada, o mesmo movimento do braco gira a mira de um tanto diferente "
        + "dependendo da velocidade. Desligar torna a mira consistente e treinavel.";

    public override string ExpectedGain => "Nao muda FPS; muda sua consistencia de mira";

    public override TweakCategory Category => TweakCategory.Input;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "0"),
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "0"),
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Mouse", "MouseThreshold2", "0")
    ];
}

/// <summary>Aplicativos da Microsoft Store rodando em segundo plano.</summary>
public sealed class BackgroundAppsTweak : RegistryTweak
{
    public override string Id => "system.background-apps";

    public override string Name => "Aplicativos em segundo plano desligados";

    public override string Description =>
        "Impede que aplicativos da Microsoft Store fiquem acordando sozinhos para sincronizar "
        + "enquanto voce joga.";

    public override string ExpectedGain => "Libera RAM e evita travadas curtas no meio da partida";

    public override TweakCategory Category => TweakCategory.Startup;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1)
    ];
}

/// <summary>Efeitos visuais do Windows.</summary>
public sealed class VisualEffectsTweak : RegistryTweak
{
    public override string Id => "system.visual-effects";

    public override string Name => "Efeitos visuais reduzidos";

    public override string Description =>
        "Desliga animacoes, transparencias e sombras da interface do Windows. O sistema fica "
        + "com aparencia mais seca, porem responde na hora.";

    public override string ExpectedGain => "Alt-tab mais rapido e um pouco de GPU liberada";

    public override TweakCategory Category => TweakCategory.Interface;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0),
        RegistryValueSpec.Text(RegistryHive.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "0")
    ];
}

/// <summary>Limitacao de energia por processo (Power Throttling).</summary>
public sealed class PowerThrottlingTweak : RegistryTweak
{
    public override string Id => "system.power-throttling";

    public override string Name => "Limitacao de energia por processo desligada";

    public override string Description =>
        "O Windows economiza energia rebaixando processos que julga secundarios. As vezes ele "
        + "julga errado e rebaixa justamente uma thread do jogo.";

    public override string ExpectedGain => "Menos quedas bruscas de FPS, principalmente em notebook";

    public override TweakCategory Category => TweakCategory.Power;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1)
    ];
}

/// <summary>Widgets e Noticias e interesses.</summary>
public sealed class WidgetsTweak : RegistryTweak
{
    public override string Id => "system.widgets";

    public override string Name => "Widgets e Noticias desligados";

    public override string Description =>
        "O painel de Widgets mantem um processo carregando noticias e previsao do tempo o tempo "
        + "inteiro, mesmo fechado.";

    public override string ExpectedGain => "Menos CPU e RAM ocupadas em segundo plano";

    public override TweakCategory Category => TweakCategory.Interface;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0)
    ];
}
