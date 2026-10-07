using PhantonBoost.Bench;
using Xunit;

namespace PhantonBoost.Bench.Tests;

/// <summary>
/// O descarte da largada da medicao.
/// <para>
/// Nasceu de um numero errado que o produto mostrou na tela: "-31,2% no 1% low" depois
/// de otimizar. As capturas estavam guardadas, e nelas 40% dos piores quadros caiam nos
/// tres primeiros segundos - o alt-tab de volta para o jogo, nao o jogo. Descartando a
/// largada, as mesmas duas capturas davam -4%: a queda inteira era da medicao.
/// </para>
/// <para>
/// E o teste que mais importa deste projeto, porque o erro que ele cobre nao parece
/// erro: um 1% low baixo e indistinguivel de uma maquina que trava de verdade.
/// </para>
/// </summary>
public sealed class AquecimentoTests
{
    /// <summary>Quadros de 10 ms: dois segundos de corte tem que levar os 200 primeiros.</summary>
    [Fact]
    public void Corta_por_tempo_acumulado_e_nao_por_quantidade()
    {
        var frames = Enumerable.Repeat(10.0, 1000).ToList();

        var restantes = BenchmarkService.SemAquecimento(frames, TimeSpan.FromSeconds(2));

        Assert.Equal(800, restantes.Count);
    }

    /// <summary>
    /// O caso real: uma rajada lenta na largada e jogo estavel depois.
    /// <para>
    /// A rajada precisa passar de 1% dos quadros para mandar no numero - abaixo disso ela
    /// fica acima do percentil e nao e lida. E por isso que o defeito aparecia e sumia
    /// entre medicoes: tres segundos de alt-tab num jogo a 140 FPS sao ~1,2% dos quadros,
    /// em cima da linha. Um alt-tab um pouco mais lento cruzava, e o 1% low despencava.
    /// </para>
    /// </summary>
    [Fact]
    public void A_rajada_da_largada_sai_do_calculo_do_1_porcento_low()
    {
        var frames = new List<double>();
        frames.AddRange(Enumerable.Repeat(30.0, 100));   // 3 s de alt-tab = 1,2% dos quadros
        frames.AddRange(Enumerable.Repeat(7.0, 8143));   // 57 s de jogo

        var comLargada = BenchmarkMetrics.FromFrameTimes(frames);
        var semLargada = BenchmarkMetrics.FromFrameTimes(
            BenchmarkService.SemAquecimento(frames, TimeSpan.FromSeconds(5)));

        // Com a largada dentro, o 1% low descreve o alt-tab: 1000/30 = ~33 FPS.
        Assert.Equal(33.3, comLargada.OnePercentLowFps, precision: 1);

        // Sem ela, descreve o jogo: 1000/7 = ~143 FPS.
        Assert.Equal(142.9, semLargada.OnePercentLowFps, precision: 1);
    }

    /// <summary>
    /// Captura curta demais devolve o que tem, em vez de nada.
    /// <para>
    /// Uma medicao interrompida aos tres segundos com aquecimento de cinco nao pode virar
    /// "nenhum quadro capturado": o usuario perderia a medicao por um detalhe de
    /// metodologia, sem entender o porque.
    /// </para>
    /// </summary>
    [Fact]
    public void Captura_menor_que_o_aquecimento_devolve_tudo()
    {
        var frames = Enumerable.Repeat(10.0, 100).ToList(); // 1 s

        var restantes = BenchmarkService.SemAquecimento(frames, TimeSpan.FromSeconds(5));

        Assert.Equal(100, restantes.Count);
    }

    [Fact]
    public void Lista_vazia_nao_quebra()
    {
        Assert.Empty(BenchmarkService.SemAquecimento([], TimeSpan.FromSeconds(5)));
    }
}
