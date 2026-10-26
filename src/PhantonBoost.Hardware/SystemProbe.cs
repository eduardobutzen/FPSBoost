using System.Management;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Hardware.Native;
using Microsoft.Win32;

namespace PhantonBoost.Hardware;

/// <summary>
/// Leitura do hardware e do Windows. Estritamente somente-leitura: nada aqui altera o sistema.
/// Cada bloco falha de forma isolada, porque WMI quebrado em uma classe nao pode
/// impedir o painel inteiro de abrir.
/// </summary>
public sealed class SystemProbe
{
    public Task<SystemProfile> ProbeAsync(CancellationToken ct = default) =>
        Task.Run(Probe, ct);

    public SystemProfile Probe()
    {
        return new SystemProfile(
            Cpu: ReadCpu(),
            Gpus: ReadGpus(),
            Memory: ReadMemory(),
            Disks: ReadDisks(),
            Displays: Safe(DisplayApi.Enumerate, Array.Empty<DisplayInfo>(), "monitores"),
            Os: ReadOs());
    }

    private static CpuInfo ReadCpu() => Safe(() =>
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor");

        foreach (var obj in searcher.Get().Cast<ManagementObject>())
        {
            using (obj)
            {
                return new CpuInfo(
                    Name: (obj["Name"] as string)?.Trim() ?? "CPU desconhecida",
                    PhysicalCores: ToInt(obj["NumberOfCores"]),
                    LogicalCores: ToInt(obj["NumberOfLogicalProcessors"]),
                    MaxClockMhz: ToInt(obj["MaxClockSpeed"]));
            }
        }

        return FallbackCpu();
    }, FallbackCpu(), "CPU");

    private static CpuInfo FallbackCpu() =>
        new("CPU desconhecida", 0, Environment.ProcessorCount, 0);

    private static IReadOnlyList<GpuInfo> ReadGpus() => Safe(() =>
    {
        var gpus = new List<GpuInfo>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, DriverVersion, DriverDate, AdapterRAM FROM Win32_VideoController");

        foreach (var obj in searcher.Get().Cast<ManagementObject>())
        {
            using (obj)
            {
                var name = (obj["Name"] as string)?.Trim() ?? "GPU desconhecida";

                gpus.Add(new GpuInfo(
                    Name: name,
                    Vendor: VendorOf(name),
                    DriverVersion: (obj["DriverVersion"] as string)?.Trim() ?? "?",
                    DriverDate: ParseCimDate(obj["DriverDate"] as string),
                    VramBytes: ReadVram(name, obj["AdapterRAM"])));
            }
        }

        return (IReadOnlyList<GpuInfo>)gpus;
    }, Array.Empty<GpuInfo>(), "GPU");

    /// <summary>
    /// AdapterRAM e uint32 e satura em 4 GB, entao placas modernas aparecem erradas.
    /// O valor correto esta em qwMemorySize na chave da classe de display do driver.
    /// </summary>
    private static long ReadVram(string gpuName, object? adapterRam)
    {
        const string classKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(classKey);

            foreach (var subName in root?.GetSubKeyNames() ?? [])
            {
                if (!subName.All(char.IsDigit))
                {
                    continue;
                }

                using var sub = root!.OpenSubKey(subName);
                if (sub?.GetValue("DriverDesc") is not string desc ||
                    !desc.Equals(gpuName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (sub.GetValue("HardwareInformation.qwMemorySize") is long qw && qw > 0)
                {
                    return qw;
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"VRAM via registro indisponivel para {gpuName}: {ex.Message}");
        }

        return ToInt64(adapterRam);
    }

    private static MemoryInfo ReadMemory() => Safe(() =>
    {
        var modules = new List<MemoryModule>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Capacity, Speed, ConfiguredClockSpeed, PartNumber, SMBIOSMemoryType FROM Win32_PhysicalMemory");

        foreach (var obj in searcher.Get().Cast<ManagementObject>())
        {
            using (obj)
            {
                modules.Add(new MemoryModule(
                    PartNumber: (obj["PartNumber"] as string)?.Trim(),
                    CapacityBytes: ToInt64(obj["Capacity"]),
                    ConfiguredSpeedMhz: ToInt(obj["ConfiguredClockSpeed"]),
                    MaxSpeedMhz: ToInt(obj["Speed"]),
                    Type: ToInt(obj["SMBIOSMemoryType"]) switch
                    {
                        24 => MemoryType.Ddr3,
                        26 => MemoryType.Ddr4,
                        34 => MemoryType.Ddr5,
                        _ => MemoryType.Unknown
                    }));
            }
        }

        return new MemoryInfo(modules.Sum(m => m.CapacityBytes), modules);
    }, new MemoryInfo(0, []), "memoria");

    private static IReadOnlyList<DiskInfo> ReadDisks() => Safe(() =>
    {
        var mediaByIndex = ReadPhysicalDiskMedia();
        var disks = new List<DiskInfo>();

        // SELECT * e obrigatorio aqui: uma projecao deixa o objeto sem __PATH e
        // GetRelated passa a falhar, que era o motivo das letras de unidade virem vazias.
        using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");

        foreach (var drive in searcher.Get().Cast<ManagementObject>())
        {
            using (drive)
            {
                var index = ToInt(drive["Index"]);
                var letras = ReadDriveLetters(drive);

                disks.Add(new DiskInfo(
                    Model: (drive["Model"] as string)?.Trim() ?? "Disco desconhecido",
                    Media: mediaByIndex.GetValueOrDefault(index, MediaKind.Unknown),
                    SizeBytes: ToInt64(drive["Size"]),
                    DriveLetters: letras,
                    FreeBytes: EspacoLivre(letras)));
            }
        }

        return (IReadOnlyList<DiskInfo>)disks;
    }, Array.Empty<DiskInfo>(), "discos");

    /// <summary>
    /// Espaco livre somado das unidades do disco.
    /// <para>
    /// Vem do <see cref="DriveInfo"/>, e nao de outra consulta WMI: aqui a pergunta e
    /// quanto cabe para quem escreve, e e isso que o sistema de arquivos responde -
    /// descontando cota e area reservada, que a capacidade bruta do disco ignora.
    /// </para>
    /// </summary>
    private static long EspacoLivre(IReadOnlyList<string> letras)
    {
        var total = 0L;

        foreach (var letra in letras)
        {
            try
            {
                var unidade = new DriveInfo(letra);

                if (unidade.IsReady)
                {
                    total += unidade.AvailableFreeSpace;
                }
            }
            catch (Exception ex)
            {
                // Unidade sem midia, sem permissao ou removida no meio da varredura.
                // Nao medir uma nao invalida o retrato das outras.
                AppLog.Debug($"Nao consegui medir o espaco livre de {letra}: {ex.Message}");
            }
        }

        return total;
    }

    /// <summary>MSFT_PhysicalDisk e a fonte confiavel de SSD vs HDD (MediaType 3 = HDD, 4 = SSD).</summary>
    private static Dictionary<int, MediaKind> ReadPhysicalDiskMedia()
    {
        var map = new Dictionary<int, MediaKind>();

        try
        {
            var scope = new ManagementScope(@"\\.\ROOT\Microsoft\Windows\Storage");
            using var searcher = new ManagementObjectSearcher(
                scope, new ObjectQuery("SELECT DeviceId, MediaType FROM MSFT_PhysicalDisk"));

            foreach (var disk in searcher.Get().Cast<ManagementObject>())
            {
                using (disk)
                {
                    if (!int.TryParse(disk["DeviceId"]?.ToString(), out var id))
                    {
                        continue;
                    }

                    map[id] = ToInt(disk["MediaType"]) switch
                    {
                        3 => MediaKind.Hdd,
                        4 => MediaKind.Ssd,
                        5 => MediaKind.Scm,
                        _ => MediaKind.Unknown
                    };
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"MSFT_PhysicalDisk indisponivel: {ex.Message}");
        }

        return map;
    }

    private static List<string> ReadDriveLetters(ManagementObject drive)
    {
        var letters = new List<string>();

        try
        {
            foreach (var partition in drive.GetRelated("Win32_DiskPartition").Cast<ManagementObject>())
            {
                using (partition)
                {
                    foreach (var logical in partition.GetRelated("Win32_LogicalDisk").Cast<ManagementObject>())
                    {
                        using (logical)
                        {
                            if (logical["DeviceID"] is string letter)
                            {
                                letters.Add(letter);
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Letras de unidade indisponiveis: {ex.Message}");
        }

        return letters;
    }

    private static OsInfo ReadOs() => Safe(() =>
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");

        var build = int.TryParse(key?.GetValue("CurrentBuildNumber") as string, out var b) ? b : 0;
        var product = key?.GetValue("ProductName") as string ?? "Windows";

        // ProductName ainda diz "Windows 10" no Windows 11; quem manda e o numero do build.
        if (build >= 22000 && product.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
        {
            product = product.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
        }

        return new OsInfo(
            ProductName: product,
            DisplayVersion: key?.GetValue("DisplayVersion") as string ?? "?",
            BuildNumber: build,
            UpdateBuildRevision: key?.GetValue("UBR") as int? ?? 0);
    }, new OsInfo("Windows", "?", 0, 0), "Windows");

    private static GpuVendor VendorOf(string name) =>
        name.Contains("nvidia", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("geforce", StringComparison.OrdinalIgnoreCase)
            ? GpuVendor.Nvidia
            : name.Contains("amd", StringComparison.OrdinalIgnoreCase) ||
              name.Contains("radeon", StringComparison.OrdinalIgnoreCase)
                ? GpuVendor.Amd
                : name.Contains("intel", StringComparison.OrdinalIgnoreCase)
                    ? GpuVendor.Intel
                    : GpuVendor.Unknown;

    private static DateTime? ParseCimDate(string? cim)
    {
        if (string.IsNullOrWhiteSpace(cim))
        {
            return null;
        }

        try
        {
            return ManagementDateTimeConverter.ToDateTime(cim);
        }
        catch
        {
            return null;
        }
    }

    private static int ToInt(object? value) =>
        value is not null && int.TryParse(value.ToString(), out var i) ? i : 0;

    private static long ToInt64(object? value) =>
        value is not null && long.TryParse(value.ToString(), out var l) ? l : 0;

    private static T Safe<T>(Func<T> read, T fallback, string what)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Falha ao ler {what}: {ex.Message}");
            return fallback;
        }
    }
}
