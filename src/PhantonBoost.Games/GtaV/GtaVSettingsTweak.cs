using System.Xml.Linq;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Games.GtaV;

/// <summary>
/// Preset de desempenho do GTA V, nas duas versoes (Enhanced e Legacy).
/// <para>
/// Este e o unico preset do painel que troca aparencia por FPS de forma visivel, e o texto
/// diz isso na cara do usuario. GTA V e um jogo que as pessoas jogam para olhar; quem quer
/// paisagem nao deve ligar isto, e quem quer quadro nao deve ficar sem saber o preco.
/// </para>
/// </summary>
public sealed class GtaVSettingsTweak : TweakBase
{
    /// <summary>
    /// No settings.xml do GTA V os niveis de qualidade comecam em zero, entao zero e sempre
    /// o mais leve. LodScale e uma escala continua de distancia de desenho.
    /// </summary>
    private static readonly (string Element, string Value, string Why)[] Changes =
    [
        ("MSAA", "0", "anti-serrilhado desligado, o ajuste mais caro do jogo"),
        ("MSAAFragments", "0", "fragmentos de MSAA zerados"),
        ("MSAAQuality", "0", "qualidade de MSAA zerada"),
        ("ReflectionMSAA", "0", "anti-serrilhado dos reflexos desligado"),
        ("Tessellation", "0", "tesselacao desligada"),
        ("ShaderQuality", "0", "sombreadores no minimo"),
        ("ShadowQuality", "0", "sombras no minimo"),
        ("ReflectionQuality", "0", "reflexos no minimo"),
        ("ParticleQuality", "0", "particulas no minimo"),
        ("GrassQuality", "0", "vegetacao no minimo, que pesa muito no campo"),
        ("PostFX", "0", "pos-processamento no minimo"),
        ("LodScale", "0.700000", "distancia de desenho reduzida, o que alivia o processador na cidade"),
        ("VSync", "0", "sincronizacao vertical desligada")
    ];

    public override string Id => "game.gtav.settings";

    public override string Name => "GTA V: preset de desempenho";

    public override string Description =>
        "Ajusta o settings.xml do GTA V (Enhanced e Legacy) para o maximo de quadros: "
        + string.Join("; ", Changes.Select(c => c.Why)) + ". "
        + "Textura e filtragem nao sao tocadas, porque custam pouco e mudam muito a aparencia.";

    public override string ExpectedGain =>
        "Ganho grande em FPS, com perda de qualidade visual visivel - e a troca mais dura do painel";

    public override TweakCategory Category => TweakCategory.Game;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => GameTag.GtaV;

    public override string? ConsentWarning =>
        "Este preset deixa o GTA V nitidamente mais feio: sem anti-serrilhado, com sombras e "
        + "reflexos no minimo e menos vegetacao ao longe. Vale muito para quem joga GTA Online "
        + "e quer fluidez, e vale pouco para quem joga a campanha pela paisagem. "
        + "Da para desfazer no Historico a qualquer momento.";

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (!GameLocator.IsGtaVPresent())
        {
            return Task.FromResult(CompatResult.No(
                "A configuracao do GTA V nao foi encontrada. Abra o jogo uma vez para ele criar o arquivo."));
        }

        return Task.FromResult(GameConfigFile.IsProcessRunning("GTA5", "GTA5_Enhanced", "PlayGTAV")
            ? CompatResult.No("Feche o GTA V antes de aplicar: o jogo reescreve esse arquivo ao sair.")
            : CompatResult.Ok);
    }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var expected = 0;
        var applied = 0;

        foreach (var path in GameLocator.GtaVSettingsPaths())
        {
            if (Load(path) is not { } document)
            {
                continue;
            }

            foreach (var (element, value, _) in Changes)
            {
                if (document.Descendants(element).FirstOrDefault()?.Attribute("value") is not { } attribute)
                {
                    continue;
                }

                expected++;
                if (SameNumber(attribute.Value, value)) { applied++; }
            }
        }

        return Task.FromResult(
            expected == 0 ? TweakState.Unknown
            : applied == expected ? TweakState.Applied
            : applied == 0 ? TweakState.NotApplied
            : TweakState.Partial);
    }

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        var entries = new List<RestoreEntry>();

        foreach (var path in GameLocator.GtaVSettingsPaths())
        {
            if (Load(path) is not { } document)
            {
                continue;
            }

            var changed = 0;

            foreach (var (element, value, _) in Changes)
            {
                // So mexe no que o jogo ja escreveu: elemento inventado faz o GTA V
                // descartar o arquivo inteiro e voltar tudo ao padrao.
                if (document.Descendants(element).FirstOrDefault()?.Attribute("value") is not { } attribute)
                {
                    continue;
                }

                if (!SameNumber(attribute.Value, value))
                {
                    attribute.Value = value;
                    changed++;
                }
            }

            if (changed == 0)
            {
                continue;
            }

            entries.Add(GameConfigFile.Backup(path, Id));

            try
            {
                GameConfigFile.WriteAtomic(path, document.ToString());
                AppLog.Info($"GTA V: {changed} ajuste(s) em {path}");
            }
            catch (Exception ex)
            {
                throw new TweakApplyException($"Configuracao do GTA V: {ex.Message}", entries, ex);
            }
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }

    private static XDocument? Load(string path)
    {
        try
        {
            return XDocument.Load(path);
        }
        catch (Exception ex)
        {
            AppLog.Warn($"settings.xml do GTA V ilegivel ({path}): {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// O jogo grava numeros como "0" e como "0.000000" conforme o campo. Comparar como texto
    /// marcaria como pendente algo que ja esta aplicado.
    /// </summary>
    private static bool SameNumber(string a, string b) =>
        double.TryParse(a, System.Globalization.CultureInfo.InvariantCulture, out var x)
        && double.TryParse(b, System.Globalization.CultureInfo.InvariantCulture, out var y)
        && Math.Abs(x - y) < 0.0001;
}
