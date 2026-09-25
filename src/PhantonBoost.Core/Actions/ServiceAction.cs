using System.ServiceProcess;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using Microsoft.Win32;

namespace PhantonBoost.Core.Actions;

/// <summary>Valores do campo Start de um servico no registro.</summary>
public static class ServiceStart
{
    public const int Boot = 0;
    public const int System = 1;
    public const int Automatic = 2;
    public const int Manual = 3;
    public const int Disabled = 4;
}

/// <summary>
/// Altera o modo de inicializacao de servicos do Windows.
/// O modo e escrito no registro em vez de via ChangeServiceConfig porque assim a reversao
/// usa exatamente a mesma maquinaria do resto do painel, sem um caminho especial.
/// </summary>
public static class ServiceAction
{
    private const string ServicesKey = @"SYSTEM\CurrentControlSet\Services";

    public static bool Exists(string serviceName)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"{ServicesKey}\{serviceName}");
        return key is not null;
    }

    public static TweakState Detect(string serviceName, int desiredStart)
    {
        var current = ReadStart(serviceName);

        return current is null ? TweakState.NotSupported
            : current == desiredStart ? TweakState.Applied
            : TweakState.NotApplied;
    }

    /// <summary>
    /// Ajusta o modo de inicializacao e para o servico se ele estiver rodando.
    /// O snapshot guarda o modo anterior e se estava em execucao, para que a reversao
    /// devolva o servico ao estado exato em que foi encontrado.
    /// </summary>
    public static RestoreEntry Apply(string serviceName, int desiredStart)
    {
        var previousStart = ReadStart(serviceName)
                            ?? throw new InvalidOperationException($"Servico {serviceName} nao existe.");

        var wasRunning = IsRunning(serviceName);

        var entry = new RestoreEntry(
            Kind: RestoreKind.Service,
            Target: serviceName,
            PreviousValue: $"{previousStart};{wasRunning}",
            ValueType: "ServiceConfig");

        WriteStart(serviceName, desiredStart);

        if (wasRunning && desiredStart == ServiceStart.Disabled)
        {
            TryStop(serviceName);
        }

        return entry;
    }

    public static void Restore(RestoreEntry entry)
    {
        var parts = (entry.PreviousValue ?? string.Empty).Split(';');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var start))
        {
            AppLog.Warn($"Estado de servico ilegivel no snapshot, ignorado: {entry.Target}");
            return;
        }

        WriteStart(entry.Target, start);

        if (bool.TryParse(parts[1], out var wasRunning) && wasRunning && !IsRunning(entry.Target))
        {
            TryStart(entry.Target);
        }
    }

    private static int? ReadStart(string serviceName)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"{ServicesKey}\{serviceName}");
        return key?.GetValue("Start") as int?;
    }

    private static void WriteStart(string serviceName, int start)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"{ServicesKey}\{serviceName}", writable: true)
                        ?? throw new InvalidOperationException($"Servico {serviceName} inacessivel.");

        key.SetValue("Start", start, RegistryValueKind.DWord);
    }

    private static bool IsRunning(string serviceName)
    {
        try
        {
            using var controller = new ServiceController(serviceName);
            return controller.Status is ServiceControllerStatus.Running or ServiceControllerStatus.StartPending;
        }
        catch
        {
            return false;
        }
    }

    private static void TryStop(string serviceName)
    {
        try
        {
            using var controller = new ServiceController(serviceName);
            if (!controller.CanStop)
            {
                AppLog.Info($"Servico {serviceName} nao aceita parada; o novo modo vale no proximo boot.");
                return;
            }

            controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
        }
        catch (Exception ex)
        {
            // Nao e falha de aplicacao: o modo de inicializacao ja foi gravado.
            AppLog.Info($"Servico {serviceName} nao parou agora ({ex.Message}); vale no proximo boot.");
        }
    }

    private static void TryStart(string serviceName)
    {
        try
        {
            using var controller = new ServiceController(serviceName);
            controller.Start();
            controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10));
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Servico {serviceName} nao voltou a rodar agora ({ex.Message}); vale no proximo boot.");
        }
    }
}
