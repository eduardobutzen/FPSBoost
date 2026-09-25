using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Actions;

/// <summary>
/// Troca o plano de energia ativo. E a base de tudo: sem CPU em desempenho maximo,
/// as outras otimizacoes competem com o proprio Windows rebaixando frequencia.
/// </summary>
public static partial class PowerPlanAction
{
    /// <summary>Desempenho Maximo: existe no Windows mas vem oculto na maioria das instalacoes.</summary>
    public static readonly Guid UltimatePerformance = new("e9a42b02-d5df-448d-aa00-03f14749eb61");

    /// <summary>Alto Desempenho: sempre presente, usado como alternativa.</summary>
    public static readonly Guid HighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

    public static Guid? GetActive()
    {
        var pointer = IntPtr.Zero;

        try
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out pointer) != 0 || pointer == IntPtr.Zero)
            {
                return null;
            }

            return Marshal.PtrToStructure<Guid>(pointer);
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Nao foi possivel ler o plano de energia ativo: {ex.Message}");
            return null;
        }
        finally
        {
            if (pointer != IntPtr.Zero)
            {
                LocalFree(pointer);
            }
        }
    }

    public static TweakState Detect()
    {
        var active = GetActive();

        return active is null ? TweakState.Unknown
            : active == UltimatePerformance || active == HighPerformance ? TweakState.Applied
            : TweakState.NotApplied;
    }

    /// <summary>
    /// Ativa o melhor plano disponivel: Desempenho Maximo quando da para revelar,
    /// Alto Desempenho como alternativa garantida.
    /// </summary>
    public static RestoreEntry Apply()
    {
        var previous = GetActive()
                       ?? throw new InvalidOperationException("Plano de energia atual nao pode ser lido.");

        var entry = new RestoreEntry(
            Kind: RestoreKind.PowerPlan,
            Target: "active-scheme",
            PreviousValue: previous.ToString(),
            ValueType: "Guid");

        if (TrySet(UltimatePerformance) || TrySet(RevealUltimatePerformance()) || TrySet(HighPerformance))
        {
            return entry;
        }

        throw new InvalidOperationException("Nenhum plano de alto desempenho pode ser ativado.");
    }

    public static void Restore(RestoreEntry entry)
    {
        if (Guid.TryParse(entry.PreviousValue, out var previous))
        {
            TrySet(previous);
            return;
        }

        AppLog.Warn($"Plano de energia ilegivel no snapshot, ignorado: {entry.PreviousValue}");
    }

    private static bool TrySet(Guid? scheme)
    {
        if (scheme is not { } guid)
        {
            return false;
        }

        var value = guid;
        var result = PowerSetActiveScheme(IntPtr.Zero, ref value);

        if (result != 0)
        {
            AppLog.Debug($"Plano {guid} nao pode ser ativado (codigo {result}).");
            return false;
        }

        return true;
    }

    /// <summary>
    /// O plano Desempenho Maximo so aparece depois de duplicado. O powercfg imprime o GUID
    /// resultante, que nem sempre e o mesmo do original, entao ele e lido da saida em vez
    /// de presumido.
    /// </summary>
    private static Guid? RevealUltimatePerformance()
    {
        try
        {
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = $"-duplicatescheme {UltimatePerformance}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (process is null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(10_000);

            var match = GuidPattern().Match(output);
            return match.Success && Guid.TryParse(match.Value, out var guid) ? guid : null;
        }
        catch (Exception ex)
        {
            AppLog.Debug($"powercfg -duplicatescheme falhou: {ex.Message}");
            return null;
        }
    }

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr userRootPowerKey, ref Guid schemeGuid);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);
}
