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

    /// <summary>
    /// Tempo jogado fora no comeco de cada medicao.
    /// <para>
    /// Entre clicar em "Medir" e o jogo voltar para a frente passam alguns segundos, e
    /// esses segundos nao sao jogo: sao o alt-tab, a tela cheia sendo retomada e as
    /// texturas voltando para a memoria da placa. Eles produzem uma rajada de quadros de
    /// 20 a 60 ms que nao representa nada do que o jogador sente jogando.
    /// </para>
    /// <para>
    /// E o 1% low e feito exatamente dos piores quadros, entao essa rajada <b>era</b> o
    /// 1% low. Medido nas capturas reais de uma sessao de CS2: 40% dos piores quadros
    /// caiam nos tres primeiros segundos, e por isso duas medicoes da mesma maquina, com
    /// a mesma configuracao, davam 71,8 e 49,4 de 1% low - a diferenca era o alt-tab ter
    /// demorado mais numa delas. Descartando a largada, as mesmas duas capturas davam
    /// 76,9 e 73,7: a queda de 31% que a tela anunciava era inteira da medicao.
    /// </para>
    /// <para>
    /// A captura e esticada por este tanto em vez de encurtar a medicao: quem pediu
    /// sessenta segundos de jogo continua recebendo sessenta segundos de jogo.
    /// </para>
    /// </summary>
    public static readonly TimeSpan Aquecimento = TimeSpan.FromSeconds(5);

    public static bool IsSupported => FrameCapture.IsSupported;

    /// <summary>
    /// Joga fora os quadros dos primeiros segundos de captura.
    /// <para>
    /// Corta por tempo acumulado, e nao por quantidade de quadros: um numero fixo de
    /// quadros descartaria pouco tempo quando o jogo esta rapido e tempo demais quando
    /// esta lento - exatamente ao contrario do que o problema pede.
    /// </para>
    /// </summary>
    public static IReadOnlyList<double> SemAquecimento(
        IReadOnlyList<double> frameTimesMs,
        TimeSpan aquecimento)
    {
        var corte = aquecimento.TotalMilliseconds;
        var acumulado = 0.0;
        var restantes = new List<double>();

        foreach (var d in frameTimesMs)
        {
            // Compara antes de somar: o que decide e quando o quadro <b>comecou</b>. Somando
            // primeiro, o quadro que cruza a marca entraria na conta mesmo tendo acontecido
            // quase inteiro dentro do aquecimento - e e justamente um dos lentos.
            if (acumulado >= corte)
            {
                restantes.Add(d);
            }

            acumulado += d;
        }

        // Captura curta demais para ter aquecimento e sobra: devolver vazio aqui faria a
        // medicao falhar por um detalhe de metodologia. Melhor medir o que ha.
        return restantes.Count > 0 ? restantes : frameTimesMs;
    }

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
        // Captura o aquecimento alem do tempo pedido, e o descarta logo abaixo.
        var captured = await new FrameCapture().CaptureAsync(duration + Aquecimento, remaining, ct);

        // Prefere um jogo conhecido; sem jogo, fica o que mais apresentou, para o usuario
        // ainda conseguir medir o que quiser.
        var target = captured.FirstOrDefault(c => GameOf(c.ProcessName) != GameTag.None)
                     ?? captured.FirstOrDefault();

        if (target is null || target.FrameTimesMs.Count < 30)
        {
            AppLog.Warn("Medicao sem quadros suficientes: nenhum jogo estava apresentando.");
            return null;
        }

        var medidos = SemAquecimento(target.FrameTimesMs, Aquecimento);

        AppLog.Debug($"Aquecimento descartou {target.FrameTimesMs.Count - medidos.Count} "
                     + $"de {target.FrameTimesMs.Count} quadros.");

        var run = new BenchmarkRun
        {
            Id = BenchmarkRun.NewId(),
            CapturedAt = DateTimeOffset.Now,
            Phase = phase,
            Game = GameOf(target.ProcessName),
            ProcessName = target.ProcessName,
            Metrics = BenchmarkMetrics.FromFrameTimes(medidos),
            FrameTimesMs = medidos.Select(t => Math.Round(t, 3)).ToList()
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
