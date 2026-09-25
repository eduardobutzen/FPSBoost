using PhantonBoost.Bench;
using PhantonBoost.Core.Tweaks;
using Xunit;

namespace PhantonBoost.Bench.Tests;

/// <summary>
/// Testes da matematica da medicao. E o numero que o produto mostra para justificar o
/// proprio preco: se ele estiver inflado, o painel vira a propaganda enganosa que ele
/// existe para nao ser.
/// </summary>
public sealed class BenchmarkMetricsTests
{
    [Fact]
    public void Fps_medio_e_quadros_por_tempo_total_e_nao_media_de_inversos()
    {
        // Um segundo travado no meio de quadros de 10 ms. A media dos inversos daria
        // ~91 FPS, escondendo a travada; quadros por tempo total da a verdade.
        var frames = new List<double>();
        frames.AddRange(Enumerable.Repeat(10.0, 100)); // 1000 ms
        frames.Add(1000.0);                            // 1000 ms parado

        var metrics = BenchmarkMetrics.FromFrameTimes(frames);

        Assert.Equal(101, metrics.FrameCount);
        Assert.Equal(2.0, metrics.DurationSeconds, precision: 3);
        Assert.Equal(50.5, metrics.AverageFps, precision: 1);
    }

    [Fact]
    public void Um_por_cento_low_pega_os_piores_quadros_e_nao_a_media()
    {
        // 990 quadros de 10 ms (100 FPS) e 10 de 100 ms (10 FPS).
        var frames = new List<double>();
        frames.AddRange(Enumerable.Repeat(10.0, 990));
        frames.AddRange(Enumerable.Repeat(100.0, 10));

        var metrics = BenchmarkMetrics.FromFrameTimes(frames);

        // A media fica alta, mas o 1% low precisa denunciar a travada.
        Assert.True(metrics.AverageFps > 50);
        Assert.Equal(10.0, metrics.OnePercentLowFps, precision: 1);
        Assert.Equal(100.0, metrics.WorstFrameTimeMs, precision: 1);
    }

    [Fact]
    public void Quadros_constantes_dao_media_e_low_iguais()
    {
        var frames = Enumerable.Repeat(1000.0 / 144, 1440).ToList();

        var metrics = BenchmarkMetrics.FromFrameTimes(frames);

        Assert.Equal(144, metrics.AverageFps, precision: 0);
        Assert.Equal(144, metrics.OnePercentLowFps, precision: 0);
        Assert.Equal(144, metrics.PointOnePercentLowFps, precision: 0);
    }

    [Fact]
    public void Captura_vazia_nao_quebra()
    {
        var metrics = BenchmarkMetrics.FromFrameTimes([]);

        Assert.Equal(0, metrics.FrameCount);
        Assert.Equal(0, metrics.AverageFps);
    }

    [Fact]
    public void Ganho_negativo_aparece_como_negativo()
    {
        // Otimizacao que piorou o desempenho precisa ser mostrada como piora.
        var before = Run(BenchmarkPhase.Before, 100);
        var after = Run(BenchmarkPhase.After, 80);

        var comparison = new BenchmarkComparison(before, after);

        Assert.True(comparison.AverageFpsGainPercent < 0);
        Assert.Equal(-20, comparison.AverageFpsGainPercent, precision: 0);
    }

    [Fact]
    public void Ganho_positivo_e_calculado_sobre_a_base()
    {
        var comparison = new BenchmarkComparison(Run(BenchmarkPhase.Before, 60), Run(BenchmarkPhase.After, 75));

        Assert.Equal(25, comparison.AverageFpsGainPercent, precision: 0);
    }

    [Theory]
    [InlineData("cs2", GameTag.Cs2)]
    [InlineData("CS2", GameTag.Cs2)]
    [InlineData("FortniteClient-Win64-Shipping", GameTag.Fortnite)]
    [InlineData("GTA5_Enhanced", GameTag.GtaV)]
    [InlineData("GTA5", GameTag.GtaV)]
    [InlineData("notepad", GameTag.None)]
    public void Reconhece_o_jogo_pelo_executavel(string process, GameTag expected) =>
        Assert.Equal(expected, BenchmarkService.GameOf(process));

    private static BenchmarkRun Run(BenchmarkPhase phase, double fps)
    {
        var frames = Enumerable.Repeat(1000.0 / fps, (int)fps * 10).ToList();

        return new BenchmarkRun
        {
            Id = BenchmarkRun.NewId(),
            CapturedAt = DateTimeOffset.Now,
            Phase = phase,
            Game = GameTag.Cs2,
            ProcessName = "cs2",
            Metrics = BenchmarkMetrics.FromFrameTimes(frames),
            FrameTimesMs = frames
        };
    }
}
