using PhantonBoost.Core.Tweaks;
using PhantonBoost.Games.Cs2;
using PhantonBoost.Games.Fortnite;
using PhantonBoost.Games.GtaV;
using PhantonBoost.Gpu;
using PhantonBoost.Hardware;
using PhantonBoost.Tweaks.Catalog;

namespace PhantonBoost.Tweaks;

/// <summary>
/// Monta o catalogo de otimizacoes para a maquina atual. Recebe o retrato do hardware porque
/// varias otimizacoes so fazem sentido em determinada configuracao - desativar o SysMain em
/// HD mecanico, por exemplo, deixaria o PC do usuario pior.
/// </summary>
public static class TweakCatalog
{
    public static IReadOnlyList<ITweak> Build(SystemProfile profile) =>
    [
        // Counter-Strike 2
        new Cs2VideoTweak(),
        new Cs2AutoexecTweak(),
        new Cs2LaunchOptionsTweak(),

        // Fortnite
        new FortniteSettingsTweak(profile),

        // GTA V
        new GtaVSettingsTweak(),

        // Perfis de driver por jogo
        .. GameProfiles.All.Select(spec => new NvidiaGameProfileTweak(spec, profile)),

        // Base
        new PowerPlanTweak(),
        new MaxRefreshRateTweak(),

        // Windows - seguros
        new GameModeTweak(),
        new GameDvrTweak(),
        new HagsTweak(profile),
        new PowerThrottlingTweak(),
        new BackgroundAppsTweak(),
        new WidgetsTweak(),
        new VisualEffectsTweak(),
        new MouseAccelerationTweak(),

        // Windows - avancados
        new VbsTweak(),
        new NetworkThrottlingTweak(),
        new SysMainTweak(profile),
        new DiagTrackTweak(),
        new XboxServicesTweak(),
        new MpoTweak(),

        // Energia
        new UsbSelectiveSuspendTweak(),
        new HibernateTweak(),
        new FastStartupTweak(),

        // Agendamento e resposta do sistema
        new SystemResponsivenessTweak(),
        new GamesTaskPriorityTweak(),
        new ForegroundBoostTweak(),
        new FullscreenExclusiveTweak(),
        new ErrorReportingTweak(),
        new RemoteAssistanceTweak(),

        // Rede
        new NagleTweak(),
        new DeliveryOptimizationTweak(),
        new QosReservationTweak(),

        // Disco
        new NtfsLastAccessTweak(),
        new Ntfs8Dot3Tweak(),

        // Privacidade
        new TelemetryLevelTweak(),
        new AdvertisingIdTweak(),
        new ActivityHistoryTweak(),
        new SuggestionsTweak(),
        new CortanaTweak(),

        // Interface e entrada
        new WindowAnimationsTweak(),
        new ToastNotificationsTweak(),
        new KeyboardResponseTweak(),
        new StickyKeysTweak(),

        // Inicializacao
        new StartupDelayTweak(),
        new EdgeStartupBoostTweak(),

        // Placa de video e servicos
        new TdrDelayTweak(),
        new NvidiaTelemetryTweak(),
        new PrintSpoolerTweak(),
        new RemoteRegistryTweak(),
        new WindowsSearchTweak()
    ];
}
