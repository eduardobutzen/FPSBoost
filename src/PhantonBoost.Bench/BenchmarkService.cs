using System.Text.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Bench;

/// <summary>
/// Executa e guarda as medicoes. Guardar importa tanto quanto medir: a comparacao antes e
/// depois so existe se a medicao de antes tiver sobrevivido ao reinicio que varias
/// otimizacoes exigem.
/// </summary>
public sealed class BenchmarkService(string? directory = null)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Executaveis dos jogos que o painel reconhece, para nomear a medicao.</summary>
    private static readonly (string Process, GameTag Game)[] KnownGames =
    [
        ("cs2", GameTag.Cs2),
        ("FortniteClient-Win64-Shipping", GameTag.Fortnite),
        ("GTA5_Enhanced", GameTag.GtaV),
        ("GTA5", GameTag.GtaV)
    ];

    private readonly string _directory = directory ?? AppPaths.Benchmarks;

    public static bool IsSupported => FrameCapture.IsSupported;

    /// <summary>
    /// Mede por um tempo e guarda o resultado do processo que mais apresentou quadros -
    /// que durante uma partida e o jogo.
    /// </summary>
    public async Task<BenchmarkRun?> RunAsync(
        BenchmarkPhase phase,
        TimeSpan duration,
        IProgress<TimeSpan>? remaining = null,
        CancellationToken ct = default)
    {
        var captured = await new FrameCapture().CaptureAsync(duration, remaining, ct);

        // Prefere um jogo conhecido; sem jogo, fica o que mais apresentou, para o usuario
        // ainda conseguir medir o que quiser.
        var target = captured.FirstOrDefault(c => GameOf(c.ProcessName) != GameTag.None)
                     ?? captured.FirstOrDefault();

        if (target is null || target.FrameTimesMs.Count < 30)
        {
            AppLog.Warn("Medicao sem quadros suficientes: nenhum jogo estava apresentando.");
            return null;
        }

        var run = new BenchmarkRun
        {
            Id = BenchmarkRun.NewId(),
            CapturedAt = DateTimeOffset.Now,
            Phase = phase,
            Game = GameOf(target.ProcessName),
            ProcessName = target.ProcessName,
            Metrics = BenchmarkMetrics.FromFrameTimes(target.FrameTimesMs),
            FrameTimesMs = target.FrameTimesMs.Select(t => Math.Round(t, 3)).ToList()
        };

        Save(run);

        AppLog.Info($"Medicao {run.Phase} de {run.ProcessName}: {run.Metrics.AverageFps:0.0} FPS medio, "
                    + $"{run.Metrics.OnePercentLowFps:0.0} de 1% low, {run.Metrics.FrameCount} quadros.");

        return run;
    }

    public void Save(BenchmarkRun run)
    {
        Directory.CreateDirectory(_directory);

        var path = Path.Combine(_directory, $"{run.Id}.json");
        var temp = path + ".tmp";

        File.WriteAllText(temp, JsonSerializer.Serialize(run, Json));
        File.Move(temp, path, overwrite: true);
    }

    public IReadOnlyList<BenchmarkRun> LoadAll()
    {
        Directory.CreateDirectory(_directory);

        var runs = new List<BenchmarkRun>();

        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            try
            {
                if (JsonSerializer.Deserialize<BenchmarkRun>(File.ReadAllText(file), Json) is { } run)
                {
                    runs.Add(run);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"Medicao ilegivel, ignorada: {file}", ex);
            }
        }

        return runs.OrderByDescending(r => r.CapturedAt).ToList();
    }

    /// <summary>
    /// Ultima comparacao valida: a medicao de depois mais recente contra a de antes mais
    /// recente do <b>mesmo jogo</b>. Comparar CS2 com GTA V daria um numero sem sentido.
    /// </summary>
    public BenchmarkComparison? LatestComparison()
    {
        var runs = LoadAll();

        var after = runs.FirstOrDefault(r => r.Phase == BenchmarkPhase.After);
        if (after is null)
        {
            return null;
        }

        var before = runs.FirstOrDefault(r =>
            r.Phase == BenchmarkPhase.Before
            && r.ProcessName.Equals(after.ProcessName, StringComparison.OrdinalIgnoreCase)
            && r.CapturedAt < after.CapturedAt);

        return before is null ? null : new BenchmarkComparison(before, after);
    }

    public static GameTag GameOf(string processName) =>
        KnownGames.FirstOrDefault(g =>
            g.Process.Equals(processName, StringComparison.OrdinalIgnoreCase)).Game;
}
