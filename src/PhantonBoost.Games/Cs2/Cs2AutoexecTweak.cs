using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Games.Cs2;

/// <summary>
/// Cria o autoexec.cfg do CS2.
/// <para>
/// Deliberadamente curto. Circula muita lista de autoexec com trinta comandos herdados do
/// CS:GO que o CS2 nem reconhece mais - enchem o console de erro e nao fazem nada. Aqui so
/// entra comando que foi conferido existindo no jogo atual, e cada linha diz o que faz.
/// </para>
/// </summary>
public sealed class Cs2AutoexecTweak : TweakBase
{
    private const string Marker = "// Gerado pelo PhantonBoost";

    private static readonly (string Command, string Why)[] Commands =
    [
        ("fps_max 0",
            "sem limite de quadros: com o Reflex ligado, mais quadros significam informacao mais recente na tela"),
        ("r_player_visibility_mode 1",
            "Boost Player Contrast: destaca o inimigo do cenario e nao custa FPS nenhum")
    ];

    public override string Id => "game.cs2.autoexec";

    public override string Name => "CS2: autoexec com ajustes de desempenho";

    public override string Description =>
        "Cria um autoexec.cfg enxuto na pasta do CS2, com "
        + string.Join(", e ", Commands.Select(c => c.Why)) + ". "
        + "So entram comandos conferidos no jogo atual, e nao lista herdada do CS:GO.";

    public override string ExpectedGain =>
        "Teto de FPS liberado e inimigo mais facil de enxergar, sem custo de desempenho";

    public override TweakCategory Category => TweakCategory.Game;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override GameTag Games => GameTag.Cs2;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default) =>
        Task.FromResult(GameLocator.Cs2ConfigFolder() is null
            ? CompatResult.No("A instalacao do Counter-Strike 2 nao foi encontrada.")
            : CompatResult.Ok);

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var path = AutoexecPath();

        if (path is null || !File.Exists(path))
        {
            return Task.FromResult(TweakState.NotApplied);
        }

        var text = File.ReadAllText(path);

        return Task.FromResult(Commands.All(c => text.Contains(c.Command, StringComparison.OrdinalIgnoreCase))
            ? TweakState.Applied
            : TweakState.Partial);
    }

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        var path = AutoexecPath()
                   ?? throw new InvalidOperationException("Pasta de configuracao do CS2 nao encontrada.");

        var entries = new List<RestoreEntry> { GameConfigFile.Backup(path, Id) };

        try
        {
            GameConfigFile.WriteAtomic(path, BuildContent(File.Exists(path) ? File.ReadAllText(path) : null));
            AppLog.Info($"CS2: autoexec.cfg escrito em {path}");
        }
        catch (Exception ex)
        {
            throw new TweakApplyException($"autoexec.cfg do CS2: {ex.Message}", entries, ex);
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }

    /// <summary>
    /// Preserva o que o jogador ja tinha no autoexec, removendo apenas o bloco anterior do
    /// painel. Sobrescrever a configuracao pessoal de alguem sem aviso seria imperdoavel.
    /// </summary>
    private static string BuildContent(string? existing)
    {
        var preserved = existing is null
            ? []
            : existing
                .Split('\n')
                .Select(l => l.TrimEnd('\r'))
                .SkipWhile(string.IsNullOrWhiteSpace)
                .Where(l => !l.Contains(Marker, StringComparison.OrdinalIgnoreCase))
                .Where(l => !Commands.Any(c => l.TrimStart().StartsWith(
                    c.Command.Split(' ')[0] + " ", StringComparison.OrdinalIgnoreCase)))
                .ToList();

        var lines = new List<string>();

        if (preserved.Count > 0)
        {
            lines.AddRange(preserved);
            lines.Add(string.Empty);
        }

        lines.Add($"{Marker} - pode ser removido a qualquer momento");

        foreach (var (command, why) in Commands)
        {
            lines.Add($"{command}   // {why}");
        }

        // Sem host_writeconfig o CS2 pode nao persistir o que foi executado aqui.
        lines.Add("host_writeconfig");
        lines.Add(string.Empty);

        return string.Join(Environment.NewLine, lines);
    }

    private static string? AutoexecPath()
    {
        var folder = GameLocator.Cs2ConfigFolder();
        return folder is null ? null : Path.Combine(folder, "autoexec.cfg");
    }
}
