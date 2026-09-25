using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Bench;

/// <summary>Momento da medicao em relacao as otimizacoes.</summary>
public enum BenchmarkPhase
{
    /// <summary>Antes de otimizar: e a linha de base contra a qual tudo sera comparado.</summary>
    Before,

    /// <summary>Depois de otimizar.</summary>
    After
}

/// <summary>
/// Metricas de uma medicao.
/// <para>
/// Os "lows" usam o metodo de percentil sobre o tempo de cada quadro, que e o mesmo que
/// as ferramentas de analise usam. Media de FPS por segundo nao serve: ela esconde
/// justamente a travada de 200 ms que o jogador sente.
/// </para>
/// </summary>
public sealed record BenchmarkMetrics(
    int FrameCount,
    double DurationSeconds,
    double AverageFps,
    double OnePercentLowFps,
    double PointOnePercentLowFps,
    double AverageFrameTimeMs,
    double WorstFrameTimeMs)
{
    public static BenchmarkMetrics FromFrameTimes(IReadOnlyList<double> frameTimesMs)
    {
        if (frameTimesMs.Count == 0)
        {
            return new BenchmarkMetrics(0, 0, 0, 0, 0, 0, 0);
        }

        var sorted = frameTimesMs.Order().ToList();
        var total = frameTimesMs.Sum();

        return new BenchmarkMetrics(
            FrameCount: frameTimesMs.Count,
            DurationSeconds: total / 1000.0,

            // Quadros por segundo de verdade: total de quadros dividido pelo tempo total.
            // Tirar a media de 1/tempo por quadro daria um numero maior e errado.
            AverageFps: total > 0 ? frameTimesMs.Count / (total / 1000.0) : 0,

            OnePercentLowFps: FpsAtPercentile(sorted, 0.99),
            PointOnePercentLowFps: FpsAtPercentile(sorted, 0.999),
            AverageFrameTimeMs: frameTimesMs.Average(),
            WorstFrameTimeMs: sorted[^1]);
    }

    private static double FpsAtPercentile(IReadOnlyList<double> sortedFrameTimes, double percentile)
    {
        var index = Math.Min(sortedFrameTimes.Count - 1, (int)(sortedFrameTimes.Count * percentile));
        var frameTime = sortedFrameTimes[index];

        return frameTime > 0 ? 1000.0 / frameTime : 0;
    }
}

/// <summary>
/// Uma medicao completa. O que torna o painel diferente de um "otimizador" qualquer e
/// poder colocar duas destas lado a lado e mostrar o numero, em vez de pedir confianca.
/// </summary>
public sealed record BenchmarkRun
{
    public required string Id { get; init; }

    public required DateTimeOffset CapturedAt { get; init; }

    public required BenchmarkPhase Phase { get; init; }

    /// <summary>Jogo medido, quando reconhecido. Serve para comparar apenas o que e comparavel.</summary>
    public required GameTag Game { get; init; }

    public required string ProcessName { get; init; }

    public required BenchmarkMetrics Metrics { get; init; }

    /// <summary>Tempo de cada quadro, em milissegundos, para desenhar o grafico depois.</summary>
    public required IReadOnlyList<double> FrameTimesMs { get; init; }

    public static string NewId() => DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss-fff");
}

/// <summary>Comparacao entre a medicao de antes e a de depois.</summary>
public sealed record BenchmarkComparison(BenchmarkRun Before, BenchmarkRun After)
{
    public double AverageFpsGainPercent => Percent(Before.Metrics.AverageFps, After.Metrics.AverageFps);

    public double OnePercentLowGainPercent =>
        Percent(Before.Metrics.OnePercentLowFps, After.Metrics.OnePercentLowFps);

    /// <summary>
    /// Ganho honesto: quando a medicao de depois nao melhorou, o numero vem negativo e e
    /// exibido assim mesmo. Esconder isso seria transformar a ferramenta em propaganda.
    /// </summary>
    private static double Percent(double before, double after) =>
        before > 0 ? (after - before) / before * 100.0 : 0;
}
