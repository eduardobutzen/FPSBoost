namespace PhantonBoost.Hardware;

public enum GpuVendor { Nvidia, Amd, Intel, Unknown }

public enum MediaKind { Unknown, Hdd, Ssd, Scm }

public sealed record CpuInfo(
    string Name,
    int PhysicalCores,
    int LogicalCores,
    int MaxClockMhz);

public sealed record GpuInfo(
    string Name,
    GpuVendor Vendor,
    string DriverVersion,
    DateTime? DriverDate,
    long VramBytes)
{
    public double VramGb => VramBytes / 1024d / 1024d / 1024d;

    /// <summary>Driver com mais de 6 meses vira aviso: o app avisa, nunca instala sozinho.</summary>
    public bool IsDriverStale => DriverDate is { } d && (DateTime.Now - d).TotalDays > 180;
}

public enum MemoryType { Unknown, Ddr3, Ddr4, Ddr5 }

public sealed record MemoryModule(
    string? PartNumber,
    long CapacityBytes,
    int ConfiguredSpeedMhz,
    int MaxSpeedMhz,
    MemoryType Type = MemoryType.Unknown);

public sealed record MemoryInfo(long TotalBytes, IReadOnlyList<MemoryModule> Modules)
{
    /// <summary>
    /// Velocidade que cada tipo de memoria assume sem XMP/EXPO. Kit de jogo nenhum
    /// e vendido nessas frequencias: ficar parado nelas e sintoma de perfil desativado.
    /// </summary>
    private static int JedecBaseFor(MemoryType type) => type switch
    {
        MemoryType.Ddr3 => 1333,
        MemoryType.Ddr4 => 2400,
        MemoryType.Ddr5 => 4800,
        _ => 0
    };

    public double TotalGb => TotalBytes / 1024d / 1024d / 1024d;

    public int ConfiguredSpeedMhz => Modules.Count == 0 ? 0 : Modules.Max(m => m.ConfiguredSpeedMhz);

    public int RatedSpeedMhz => Modules.Count == 0 ? 0 : Modules.Max(m => m.MaxSpeedMhz);

    public MemoryType Type => Modules.Count == 0 ? MemoryType.Unknown : Modules[0].Type;

    /// <summary>
    /// Sinal forte: o proprio pente declara suportar mais do que esta entregando.
    /// Quando o SPD e lido corretamente, isso e prova de XMP/EXPO desligado.
    /// </summary>
    public bool XmpConfirmedDisabled => Modules.Count > 0 && Modules.Any(m =>
        m.MaxSpeedMhz > 0 && m.ConfiguredSpeedMhz > 0 && m.ConfiguredSpeedMhz < m.MaxSpeedMhz - 50);

    /// <summary>
    /// Sinal fraco, porem o mais comum na pratica: muitas placas-mae reportam a velocidade
    /// negociada tambem no campo nominal, entao o sinal forte nunca dispara. Nesses casos,
    /// memoria parada na frequencia JEDEC base denuncia o perfil desligado.
    /// </summary>
    public bool XmpProbablyDisabled
    {
        get
        {
            if (XmpConfirmedDisabled)
            {
                return false;
            }

            var jedec = JedecBaseFor(Type);
            return jedec > 0 && ConfiguredSpeedMhz > 0 && ConfiguredSpeedMhz <= jedec;
        }
    }

    public string TypeLabel => Type switch
    {
        MemoryType.Ddr3 => "DDR3",
        MemoryType.Ddr4 => "DDR4",
        MemoryType.Ddr5 => "DDR5",
        _ => "RAM"
    };
}

/// <param name="FreeBytes">
/// Soma do espaco livre das unidades deste disco. Zero quando nao ha letra montada ou
/// nao deu para medir.
/// </param>
public sealed record DiskInfo(
    string Model,
    MediaKind Media,
    long SizeBytes,
    IReadOnlyList<string> DriveLetters,
    long FreeBytes = 0)
{
    public double SizeGb => SizeBytes / 1024d / 1024d / 1024d;

    public double FreeGb => FreeBytes / 1024d / 1024d / 1024d;

    /// <summary>
    /// Fracao livre, de 0 a 1. Nulo quando o tamanho e desconhecido.
    /// <para>
    /// A fracao importa mais que os gigabytes soltos: SSD perde desempenho de escrita
    /// quando sobra pouco espaco <i>proporcional</i>, porque o cache rapido dele vive
    /// justamente nas celulas vazias.
    /// </para>
    /// </summary>
    public double? FreeFraction => SizeBytes > 0 ? FreeBytes / (double)SizeBytes : null;
}

public sealed record DisplayInfo(
    string DeviceName,
    string FriendlyName,
    bool IsPrimary,
    int Width,
    int Height,
    int CurrentRefreshHz,
    int MaxRefreshHz)
{
    /// <summary>
    /// Monitor de 144 Hz rodando a 60 Hz e um dos erros mais comuns e mais caros que existe.
    /// Custa um clique para corrigir e o ganho percebido e enorme.
    /// </summary>
    public bool IsBelowMaxRefresh => MaxRefreshHz > CurrentRefreshHz + 1;
}

public sealed record OsInfo(
    string ProductName,
    string DisplayVersion,
    int BuildNumber,
    int UpdateBuildRevision)
{
    public bool IsWindows11 => BuildNumber >= 22000;

    public string FullVersion => $"{ProductName} {DisplayVersion} (build {BuildNumber}.{UpdateBuildRevision})";
}

/// <summary>
/// Retrato completo da maquina. Toda decisao do painel (quais otimizacoes oferecer,
/// qual preset de jogo escolher) parte daqui.
/// </summary>
public sealed record SystemProfile(
    CpuInfo Cpu,
    IReadOnlyList<GpuInfo> Gpus,
    MemoryInfo Memory,
    IReadOnlyList<DiskInfo> Disks,
    IReadOnlyList<DisplayInfo> Displays,
    OsInfo Os)
{
    /// <summary>GPU dedicada preferida: NVIDIA/AMD na frente da integrada Intel.</summary>
    public GpuInfo? PrimaryGpu => Gpus
        .OrderByDescending(g => g.Vendor is GpuVendor.Nvidia or GpuVendor.Amd)
        .ThenByDescending(g => g.VramBytes)
        .FirstOrDefault();

    public DisplayInfo? PrimaryDisplay => Displays.FirstOrDefault(d => d.IsPrimary) ?? Displays.FirstOrDefault();
}
