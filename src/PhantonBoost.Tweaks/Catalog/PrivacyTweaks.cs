using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Nivel de coleta de dados de diagnostico. O servico que envia isso ja tem otimizacao
/// propria; aqui e a politica que define o que seria enviado.
/// </summary>
public sealed class TelemetryLevelTweak : RegistryTweak
{
    public override string Id => "privacy.telemetry";

    public override string Name => "Coleta de diagnostico no minimo";

    public override string Description =>
        "Reduz ao minimo permitido o que o Windows coleta e envia sobre o uso da maquina.";

    public override string ExpectedGain => "Menos trabalho de fundo; privacidade";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0)
    ];
}

/// <summary>
/// Identificador usado para perfilar anuncios entre aplicativos.
/// </summary>
public sealed class AdvertisingIdTweak : RegistryTweak
{
    public override string Id => "privacy.advertising-id";

    public override string Name => "Identificador de anuncios desligado";

    public override string Description =>
        "Impede que aplicativos usem um identificador unico seu para montar perfil de "
        + "anuncios.";

    public override string ExpectedGain => "Privacidade; sem efeito em FPS";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0)
    ];
}

/// <summary>
/// A Linha do Tempo registra o que voce abriu e sincroniza com a conta Microsoft.
/// </summary>
public sealed class ActivityHistoryTweak : RegistryTweak
{
    public override string Id => "privacy.activity-history";

    public override string Name => "Historico de atividades desligado";

    public override string Description =>
        "Para de registrar e enviar quais programas e arquivos voce abriu.";

    public override string ExpectedGain => "Menos escrita e sincronizacao em fundo";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    private const string Politica = @"SOFTWARE\Policies\Microsoft\Windows\System";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine, Politica, "EnableActivityFeed", 0),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine, Politica, "PublishUserActivities", 0),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine, Politica, "UploadUserActivities", 0)
    ];
}

/// <summary>
/// Sugestoes no menu Iniciar, dicas na tela de bloqueio e aplicativos que o Windows
/// instala sozinho. Tudo isso baixa conteudo em segundo plano.
/// </summary>
public sealed class SuggestionsTweak : RegistryTweak
{
    public override string Id => "privacy.suggestions";

    public override string Name => "Sugestoes e instalacoes automaticas desligadas";

    public override string Description =>
        "Desliga as sugestoes do menu Iniciar, as dicas do Windows e a instalacao "
        + "silenciosa de aplicativos promovidos.";

    public override string ExpectedGain => "Menos download e escrita em segundo plano";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    private const string Conteudo =
        @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, Conteudo, "SystemPaneSuggestionsEnabled", 0),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, Conteudo, "SilentInstalledAppsEnabled", 0),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, Conteudo, "SubscribedContent-338388Enabled", 0),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, Conteudo, "SubscribedContent-338389Enabled", 0),
        RegistryValueSpec.Dword(RegistryHive.CurrentUser, Conteudo, "SubscribedContent-310093Enabled", 0),
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1)
    ];
}

/// <summary>
/// A Cortana mantem processo residente mesmo sem ser chamada.
/// </summary>
public sealed class CortanaTweak : RegistryTweak
{
    public override string Id => "privacy.cortana";

    public override string Name => "Cortana desligada";

    public override string Description =>
        "Impede a Cortana de carregar. A busca do menu Iniciar continua funcionando para "
        + "arquivos e programas do seu PC.";

    public override string ExpectedGain => "Um processo residente a menos";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0)
    ];
}
