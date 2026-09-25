using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Games.Cs2;

/// <summary>
/// Opcoes de inicializacao do CS2 na Steam.
/// <para>
/// Curta de proposito. A Source 2 ja distribui trabalho entre nucleos sozinha, entao
/// <c>-threads</c> so atrapalha, e <c>-high</c> promove o jogo acima de processos do proprio
/// Windows, o que costuma causar travada em vez de resolver. Fica o que realmente ajuda.
/// </para>
/// </summary>
public sealed class Cs2LaunchOptionsTweak : TweakBase
{
    private const string AppId = "730";

    private static readonly string[] Wanted =
    [
        "-novid",              // pula a animacao de abertura
        "-nojoy",              // nao carrega o subsistema de controle, que ninguem usa em CS2
        "+exec autoexec.cfg"   // garante que o autoexec do painel seja executado
    ];

    public override string Id => "game.cs2.launch-options";

    public override string Name => "CS2: opcoes de inicializacao";

    public override string Description =>
        "Acrescenta -novid e -nojoy nas opcoes de inicializacao do CS2, e garante a execucao do "
        + "autoexec. O que voce ja tinha escrito ali e preservado. "
        + "Nao entram -high nem -threads: os dois costumam piorar em vez de ajudar na Source 2.";

    public override string ExpectedGain => "Abertura mais rapida e menos subsistema carregado a toa";

    public override TweakCategory Category => TweakCategory.Game;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => GameTag.Cs2;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        if (GameLocator.SteamAccounts().Count == 0)
        {
            return Task.FromResult(CompatResult.No("Nenhuma conta da Steam foi encontrada nesta maquina."));
        }

        // A Steam mantem o localconfig.vdf em memoria e o reescreve ao fechar, apagando
        // qualquer edicao externa. Melhor recusar do que aplicar e sumir.
        return Task.FromResult(GameConfigFile.IsProcessRunning("steam")
            ? CompatResult.No("Feche a Steam antes de aplicar: ela reescreve esse arquivo ao sair e desfaz a mudanca.")
            : CompatResult.Ok);
    }

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var accounts = GameLocator.SteamAccounts();
        if (accounts.Count == 0)
        {
            return Task.FromResult(TweakState.NotSupported);
        }

        var applied = accounts.Count(a =>
        {
            var current = ReadLaunchOptions(File.ReadAllText(a.LocalConfigPath));
            return current is not null && Wanted.All(w => current.Contains(w, StringComparison.OrdinalIgnoreCase));
        });

        return Task.FromResult(
            applied == accounts.Count ? TweakState.Applied
            : applied == 0 ? TweakState.NotApplied
            : TweakState.Partial);
    }

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        var entries = new List<RestoreEntry>();

        foreach (var account in GameLocator.SteamAccounts())
        {
            var text = File.ReadAllText(account.LocalConfigPath);

            var block = KeyValuesText.FindBlock(text, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", AppId);
            if (block is null)
            {
                AppLog.Debug($"Conta {account.UserId} nao tem CS2 registrado; ignorada.");
                continue;
            }

            var current = KeyValuesText.ReadValue(text, "LaunchOptions", block);
            var merged = Merge(current);

            if (merged == current)
            {
                continue;
            }

            entries.Add(GameConfigFile.Backup(account.LocalConfigPath, Id));

            try
            {
                if (current is null)
                {
                    KeyValuesText.InsertIntoBlock(ref text, block.Value, "LaunchOptions", merged);
                }
                else if (!KeyValuesText.TryReplaceValue(ref text, "LaunchOptions", merged, block))
                {
                    continue;
                }

                GameConfigFile.WriteAtomic(account.LocalConfigPath, text);
                AppLog.Info($"CS2: opcoes de inicializacao da conta {account.UserId} = {merged}");
            }
            catch (Exception ex)
            {
                throw new TweakApplyException($"Opcoes de inicializacao do CS2: {ex.Message}", entries, ex);
            }
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }

    /// <summary>
    /// Acrescenta o que falta sem apagar o que o jogador ja usava. Alguem que joga com
    /// <c>-w 1280</c> nao pode perder isso porque instalou um otimizador.
    /// </summary>
    private static string Merge(string? current)
    {
        var existing = current?.Trim() ?? string.Empty;
        var missing = Wanted.Where(w => !existing.Contains(w, StringComparison.OrdinalIgnoreCase));

        return string.Join(" ", new[] { existing }.Concat(missing).Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
    }

    private static string? ReadLaunchOptions(string text)
    {
        var block = KeyValuesText.FindBlock(text, "UserLocalConfigStore", "Software", "Valve", "Steam", "apps", AppId);
        return block is null ? null : KeyValuesText.ReadValue(text, "LaunchOptions", block);
    }
}
