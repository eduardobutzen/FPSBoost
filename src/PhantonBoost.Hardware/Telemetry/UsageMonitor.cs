using System.Runtime.InteropServices;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Hardware.Telemetry;

/// <summary>O que esta sendo medido no grafico.</summary>
public enum UsageKind { Cpu, Gpu, Ram }

/// <summary>
/// Amostra o uso de processador, placa de video e memoria uma vez por segundo e guarda
/// a ultima janela de sessenta leituras.
/// <para>
/// Processador e memoria vem direto do Windows por chamada nativa, sem contador de
/// desempenho: contador exige pacote extra, leva um intervalo para esquentar e falha em
/// maquina com os contadores corrompidos, que nao e raro. A conta por tempo de sistema
/// nao tem nenhum desses problemas.
/// </para>
/// <para>
/// A placa de video entra por fora, porque ler uso de GPU depende do fabricante e esta
/// camada nao conhece driver nenhum. Quem sabe ler passa a funcao no construtor.
/// </para>
/// </summary>
public sealed class UsageMonitor : IDisposable
{
    /// <summary>Uma leitura por segundo, sessenta segundos de historico.</summary>
    public const int Window = 60;

    private readonly Func<double?>? _gpuProbe;
    private readonly Dictionary<UsageKind, double[]> _series = new()
    {
        [UsageKind.Cpu] = new double[Window],
        [UsageKind.Gpu] = new double[Window],
        [UsageKind.Ram] = new double[Window]
    };

    private readonly System.Threading.Timer _timer;
    private readonly Lock _gate = new();

    private ulong _lastIdle;
    private ulong _lastBusy;
    private bool _disposed;

    /// <param name="gpuProbe">Le o uso da GPU em porcentagem, ou devolve nulo se nao souber.</param>
    public UsageMonitor(Func<double?>? gpuProbe = null)
    {
        _gpuProbe = gpuProbe;

        // Primeira leitura so estabelece a base: a conta de processador e por diferenca.
        ReadCpu();

        // Uma so batida por vez, rearmada no fim de cada leitura. Com periodo fixo, uma
        // leitura que demorasse mais de um segundo faria as chamadas se empilharem.
        _timer = new System.Threading.Timer(_ => Sample(), null,
            TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
    }

    /// <summary>Avisa que ha uma leitura nova, com a serie ja atualizada.</summary>
    public event Action? Sampled;

    public bool HasGpu { get; private set; } = true;

    /// <summary>Copia da janela atual, do mais antigo para o mais recente.</summary>
    public double[] Series(UsageKind kind)
    {
        lock (_gate)
        {
            return (double[])_series[kind].Clone();
        }
    }

    public double Latest(UsageKind kind)
    {
        lock (_gate)
        {
            return _series[kind][^1];
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Dispose();
    }

    private void Sample()
    {
        try
        {
            var cpu = ReadCpu();
            var ram = ReadRam();
            var gpu = _gpuProbe?.Invoke();

            HasGpu = gpu is not null;

            lock (_gate)
            {
                Push(UsageKind.Cpu, cpu);
                Push(UsageKind.Ram, ram);
                Push(UsageKind.Gpu, gpu ?? 0);
            }

            Sampled?.Invoke();
        }
        catch (Exception ex)
        {
            // Telemetria e informativa: falhar aqui nao pode derrubar o painel.
            AppLog.Debug($"Leitura de uso falhou: {ex.Message}");
        }
        finally
        {
            if (!_disposed)
            {
                _timer.Change(TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
            }
        }
    }

    private void Push(UsageKind kind, double value)
    {
        var serie = _series[kind];

        Array.Copy(serie, 1, serie, 0, Window - 1);
        serie[^1] = Math.Clamp(value, 0, 100);
    }

    /// <summary>
    /// Uso de processador pela diferenca entre dois instantes: o tempo que o sistema passou
    /// ocupado dividido pelo tempo total decorrido.
    /// </summary>
    private double ReadCpu()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return 0;
        }

        var idleTicks = ToTicks(idle);
        // O tempo de kernel ja inclui o tempo ocioso, entao o total e kernel + usuario.
        var totalTicks = ToTicks(kernel) + ToTicks(user);

        var idleDelta = idleTicks - _lastIdle;
        var totalDelta = totalTicks - _lastBusy;

        _lastIdle = idleTicks;
        _lastBusy = totalTicks;

        return totalDelta == 0 ? 0 : (1.0 - (double)idleDelta / totalDelta) * 100.0;
    }

    private static double ReadRam()
    {
        var status = new MemoryStatusEx { dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>() };

        return GlobalMemoryStatusEx(ref status) ? status.dwMemoryLoad : 0;
    }

    private static ulong ToTicks(FileTime time) => ((ulong)time.High << 32) | time.Low;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
