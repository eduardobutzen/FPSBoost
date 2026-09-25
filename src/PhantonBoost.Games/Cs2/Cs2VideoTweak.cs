using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Games.Cs2;

/// <summary>
/// Configuracao de video do CS2, por conta da Steam.
/// <para>
/// So chaves que o proprio jogo ja escreveu sao alteradas. Inventar chave em arquivo de
/// configuracao de jogo e a receita para o jogo ignorar o arquivo inteiro ou reescreve-lo,
/// e o usuario nunca entender por que "nao funcionou".
/// </para>
/// </summary>
public sealed class Cs2VideoTweak : TweakBase
{
    /// <summary>
    /// O que muda e por que. Sombras ficam de fora de proposito: em CS2 elas sao informacao
    /// de jogo, e quem baixa sombra para ganhar FPS perde a leitura de inimigo virando
    /// esquina. Esse nao e um ganho que o painel deva tomar pelo jogador.
    /// </summary>
    private static readonly (string Key, string Value, string Why)[] Changes =
    [
        ("setting.msaa_samples", "0",
            "Anti-serrilhado MSAA desligado, que e o ajuste mais caro do CS2 em placa modesta"),
        ("setting.videocfg_ao_detail", "0",
            "Oclusao de ambiente desligada, que custa GPU sem ajudar a enxergar"),
        ("setting.videocfg_particle_detail", "0",
            "Particulas no minimo, para fumaca e granada nao derrubarem o FPS na hora do bote"),
        ("setting.videocfg_texture_detail", "0",
            "Detalhe de textura no minimo, que libera memoria de video"),
        ("setting.shaderquality", "0",
            "Sombreadores no minimo"),
        ("setting.r_low_latency", "2",
            "NVIDIA Reflex em On+Boost, o menor atraso possivel entre o clique e a tela"),
        ("setting.mat_vsync", "0",
            "Sincronizacao vertical desligada")
    ];

    public override string Id => "game.cs2.video";

    public override string Name => "CS2: configuracao de video para desempenho";

    public override string Description =>
        "Ajusta o arquivo de video do CS2 em todas as contas Steam desta maquina: "
        + string.Join("; ", Changes.Select(c => c.Why.ToLowerInvariant())) + ". "
        + "Sombras nao sao tocadas de proposito: no CS2 elas mostram inimigo antes de voce ver o inimigo.";

    public override string ExpectedGain => "Ganho grande, principalmente por desligar o MSAA";

    public override TweakCategory Category => TweakCategory.Game;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => GameTag.Cs2;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (Targets().Count == 0)
        {
            return Task.FromResult(CompatResult.No(
                "Nenhuma configuracao de video do CS2 foi encontrada. Abra o jogo uma vez para ele criar o arquivo."));
        }

        // O CS2 reescreve a configuracao ao fechar, entao editar com o jogo aberto
        // seria trabalho perdido sem o usuario entender o motivo.
        return Task.FromResult(GameConfigFile.IsProcessRunning("cs2")
            ? CompatResult.No("Feche o Counter-Strike 2 antes de aplicar: o jogo reescreve esse arquivo ao sair.")
            : CompatResult.Ok);
    }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var expected = 0;
        var applied = 0;

        foreach (var path in Targets())
        {
            var text = File.ReadAllText(path);

            foreach (var (key, value, _) in Changes)
            {
                var current = KeyValuesText.ReadValue(text, key);
                if (current is null)
                {
                    continue; // Chave ausente nesta versao do jogo: nao conta nem a favor nem contra.
                }

                expected++;
                if (current == value) { applied++; }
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

        foreach (var path in Targets())
        {
            var text = File.ReadAllText(path);
            var changed = 0;

            foreach (var (key, value, _) in Changes)
            {
                if (KeyValuesText.TryReplaceValue(ref text, key, value))
                {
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
                GameConfigFile.WriteAtomic(path, text);
                AppLog.Info($"CS2: {changed} ajuste(s) de video em {path}");
            }
            catch (Exception ex)
            {
                throw new TweakApplyException($"Configuracao de video do CS2: {ex.Message}", entries, ex);
            }
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }

    private static IReadOnlyList<string> Targets() =>
        GameLocator.SteamAccounts()
            .Select(a => a.Cs2VideoConfigPath)
            .Where(p => p is not null)
            .Select(p => p!)
            .ToList();
}
