using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;

namespace PhantonBoost.Games.Fortnite;

/// <summary>
/// Configuracao do Fortnite pelo GameUserSettings.ini, que e o arquivo que a Epic espera
/// que seja editado - todas as chaves aqui aparecem no menu de opcoes do jogo.
/// <para>
/// O Engine.ini fica de fora por decisao de produto. A Epic bloqueia e reescreve aquelas
/// edicoes, e as mais divulgadas removem vegetacao e neblina, o que e vantagem competitiva
/// sobre quem joga limpo. Este painel nao entrega vantagem injusta, entrega FPS.
/// </para>
/// </summary>
public sealed class FortniteSettingsTweak(SystemProfile profile) : TweakBase
{
    public override string Id => "game.fortnite.settings";

    public override string Name => "Fortnite: preset de desempenho";

    public override string Description =>
        "Ajusta a configuracao do Fortnite para o maximo de quadros: sombras, pos-processamento, "
        + "efeitos, vegetacao e anti-serrilhado no minimo, sincronizacao vertical e desfoque de "
        + "movimento desligados, limite de quadros liberado. "
        + $"O modo de renderizacao escolhido para a sua {GpuLabel(profile)} e {RenderingMode(profile)}. "
        + "Nada e escrito no Engine.ini: aquilo a Epic desfaz, e as versoes que circulam por ai "
        + "dao vantagem injusta.";

    public override string ExpectedGain =>
        "O maior ganho por jogo do painel: em maquina modesta, o Modo Desempenho sozinho vale de 40 a 80 FPS";

    public override TweakCategory Category => TweakCategory.Game;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => GameTag.Fortnite;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (!GameLocator.IsFortnitePresent())
        {
            return Task.FromResult(CompatResult.No(
                "A configuracao do Fortnite nao foi encontrada. Abra o jogo uma vez para ele criar o arquivo."));
        }

        return Task.FromResult(GameConfigFile.IsProcessRunning("FortniteClient-Win64-Shipping", "FortniteLauncher")
            ? CompatResult.No("Feche o Fortnite antes de aplicar: o jogo reescreve esse arquivo ao sair.")
            : CompatResult.Ok);
    }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var path = GameLocator.FortniteSettingsPath();
        if (!File.Exists(path))
        {
            return Task.FromResult(TweakState.NotSupported);
        }

        var text = File.ReadAllText(path);
        var expected = 0;
        var applied = 0;

        foreach (var (key, value) in Changes(profile))
        {
            if (IniText.ReadValue(text, key) is not { } current)
            {
                continue;
            }

            expected++;
            if (current.Equals(value, StringComparison.OrdinalIgnoreCase)) { applied++; }
        }

        return Task.FromResult(
            expected == 0 ? TweakState.Unknown
            : applied == expected ? TweakState.Applied
            : applied == 0 ? TweakState.NotApplied
            : TweakState.Partial);
    }

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        var path = GameLocator.FortniteSettingsPath();
        var text = File.ReadAllText(path);
        var changed = 0;

        foreach (var (key, value) in Changes(profile))
        {
            if (IniText.TryReplaceValue(ref text, key, value))
            {
                changed++;
            }
        }

        if (changed == 0)
        {
            return Task.FromResult(TweakSnapshot.Empty(Id));
        }

        var entries = new List<RestoreEntry> { GameConfigFile.Backup(path, Id) };

        try
        {
            GameConfigFile.WriteAtomic(path, text);
            AppLog.Info($"Fortnite: {changed} ajuste(s) em {path}");
        }
        catch (Exception ex)
        {
            throw new TweakApplyException($"Configuracao do Fortnite: {ex.Message}", entries, ex);
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }

    /// <summary>
    /// Escalabilidade no minimo. Em Unreal, sg.* usa 0 como menor nivel, e a resolucao de
    /// renderizacao e percentual - 100 mantem a nitidez e deixa o ganho vir dos efeitos.
    /// </summary>
    private static IReadOnlyList<(string Key, string Value)> Changes(SystemProfile profile) =>
    [
        ("FrameRateLimit", "0.000000"),
        ("bUseVSync", "False"),
        ("bUseDynamicResolution", "False"),
        ("bMotionBlur", "False"),
        ("PreferredRHI", RenderingMode(profile)),

        ("sg.ResolutionQuality", "100.000000"),
        ("sg.ViewDistanceQuality", "2"),
        ("sg.AntiAliasingQuality", "0"),
        ("sg.ShadowQuality", "0"),
        ("sg.PostProcessQuality", "0"),
        ("sg.TextureQuality", "0"),
        ("sg.EffectsQuality", "0"),
        ("sg.FoliageQuality", "0"),
        ("sg.ShadingQuality", "0")
    ];

    /// <summary>
    /// Modo de renderizacao pela placa detectada. DX12 distribui as chamadas de desenho entre
    /// nucleos e ajuda em placa moderna; em placa antiga ele adiciona compilacao de shader e
    /// troca FPS por travadinha, entao ali DX11 e a escolha melhor.
    /// </summary>
    private static string RenderingMode(SystemProfile profile) =>
        profile.PrimaryGpu is { } gpu && SupportsModernRendering(gpu) ? "dx12" : "dx11";

    private static bool SupportsModernRendering(GpuInfo gpu)
    {
        var name = gpu.Name;

        // RTX e RX 6000 em diante lidam bem com DX12; GTX 10xx e anteriores, nao.
        if (name.Contains("RTX", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (gpu.Vendor == GpuVendor.Amd)
        {
            return name.Contains("RX 6", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("RX 7", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("RX 9", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static string GpuLabel(SystemProfile profile) =>
        profile.PrimaryGpu?.Name ?? "placa de video";
}
