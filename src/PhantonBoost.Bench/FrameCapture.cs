using PhantonBoost.Core.Infrastructure;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace PhantonBoost.Bench;

/// <param name="ProcessId">Processo que apresentou os quadros.</param>
/// <param name="ProcessName">Nome do executavel, sem extensao.</param>
/// <param name="FrameTimesMs">Intervalo entre quadros consecutivos.</param>
public sealed record CapturedProcess(int ProcessId, string ProcessName, IReadOnlyList<double> FrameTimesMs);

/// <summary>
/// Captura de tempo de quadro pelos eventos de apresentacao do Windows.
/// <para>
/// O painel escuta o provedor DXGI e mede o intervalo entre apresentacoes. Nao ha injecao
/// de DLL nem leitura de memoria do jogo: o Windows simplesmente conta quando cada quadro
/// foi entregue. E por isso que a medicao convive com VAC, EAC e BattlEye sem risco.
/// </para>
/// <para>
/// Limite conhecido: so enxerga jogos que apresentam por Direct3D. CS2, Fortnite e GTA V
/// entram nessa conta; um jogo em Vulkan ou OpenGL nao apareceria.
/// </para>
/// </summary>
public sealed class FrameCapture
{
    private static readonly Guid DxgiProvider = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

    /// <summary>Evento emitido quando o aplicativo entrega um quadro para apresentacao.</summary>
    private const int PresentStartEventId = 42;

    /// <summary>Intervalo acima disto e alt-tab ou jogo pausado, nao quadro lento.</summary>
    private const double MaxPlausibleFrameTimeMs = 1000;

    public static bool IsSupported => TraceEventSession.IsElevated() == true;

    /// <summary>
    /// Escuta as apresentacoes durante o tempo pedido e devolve os tempos de quadro por
    /// processo, do que mais apresentou para o que menos apresentou.
    /// </summary>
    public Task<IReadOnlyList<CapturedProcess>> CaptureAsync(
        TimeSpan duration,
        IProgress<TimeSpan>? remaining = null,
        CancellationToken ct = default) =>
        Task.Run(() => Capture(duration, remaining, ct), ct);

    private IReadOnlyList<CapturedProcess> Capture(
        TimeSpan duration,
        IProgress<TimeSpan>? remaining,
        CancellationToken ct)
    {
        if (!IsSupported)
        {
            // Sem isto o usuario receberia "Access Denied" cru do ETW, que nao diz nada a ele.
            throw new InvalidOperationException(
                "A medicao precisa que o painel esteja rodando como administrador.");
        }

        var timestampsByProcess = new Dictionary<int, List<double>>();

        // Nome de sessao unico: uma sessao ETW orfa de uma execucao anterior travaria esta.
        using var session = new TraceEventSession($"PhantonBoost-Bench-{Guid.NewGuid():N}");

        session.EnableProvider(DxgiProvider, TraceEventLevel.Verbose, ulong.MaxValue);

        session.Source.AllEvents += e =>
        {
            if ((int)e.ID != PresentStartEventId)
            {
                return;
            }

            if (!timestampsByProcess.TryGetValue(e.ProcessID, out var list))
            {
                timestampsByProcess[e.ProcessID] = list = [];
            }

            list.Add(e.TimeStampRelativeMSec);
        };

        using var registration = ct.Register(() => TryStop(session));
        var deadline = DateTime.UtcNow + duration;

        _ = Task.Run(async () =>
        {
            while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
            {
                remaining?.Report(deadline - DateTime.UtcNow);
                await Task.Delay(250, CancellationToken.None);
            }

            TryStop(session);
        }, CancellationToken.None);

        // Bloqueia ate a sessao ser parada pelo cronometro acima.
        session.Source.Process();

        return timestampsByProcess
            .Select(pair => new CapturedProcess(
                pair.Key,
                ProcessNameOf(pair.Key),
                ToFrameTimes(pair.Value)))
            .Where(p => p.FrameTimesMs.Count > 0)
            .OrderByDescending(p => p.FrameTimesMs.Count)
            .ToList();
    }

    /// <summary>
    /// Converte instantes de apresentacao em duracao de cada quadro, descartando os saltos
    /// que nao sao quadro lento - alt-tab, menu de pausa, jogo minimizado. Deixar esses
    /// intervalos no calculo destruiria o 1% low com uma travada que nunca existiu.
    /// </summary>
    private static IReadOnlyList<double> ToFrameTimes(List<double> timestamps)
    {
        timestamps.Sort();

        var frameTimes = new List<double>(Math.Max(0, timestamps.Count - 1));

        for (var i = 1; i < timestamps.Count; i++)
        {
            var delta = timestamps[i] - timestamps[i - 1];

            if (delta is > 0 and <= MaxPlausibleFrameTimeMs)
            {
                frameTimes.Add(delta);
            }
        }

        return frameTimes;
    }

    private static string ProcessNameOf(int pid)
    {
        try
        {
            return System.Diagnostics.Process.GetProcessById(pid).ProcessName;
        }
        catch
        {
            // O processo pode ter fechado entre a captura e a leitura.
            return $"pid {pid}";
        }
    }

    private static void TryStop(TraceEventSession session)
    {
        try
        {
            session.Stop();
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Sessao de captura ja estava parada: {ex.Message}");
        }
    }
}
