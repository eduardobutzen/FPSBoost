using System.Runtime.InteropServices;

namespace PhantonBoost.Core.Native;

/// <param name="DeviceName">Nome interno do adaptador. Ex.: \\.\DISPLAY1.</param>
/// <param name="FriendlyName">Nome do monitor para exibir ao usuario.</param>
public sealed record RawDisplay(
    string DeviceName,
    string FriendlyName,
    bool IsPrimary,
    int Width,
    int Height,
    int RefreshHz);

/// <summary>
/// Interop de video com user32: enumerar monitores, descobrir a maior taxa disponivel e
/// trocar a taxa em uso. Fica no Core porque tanto o diagnostico quanto as otimizacoes
/// dependem disso - duplicar a DEVMODE em dois projetos seria pedir divergencia.
/// </summary>
public static class DisplayInterop
{
    private const int EnumCurrentSettings = -1;
    private const uint AttachedToDesktop = 0x00000001;
    private const uint PrimaryDevice = 0x00000004;

    private const uint FieldDisplayFrequency = 0x00400000;
    private const uint FieldPelsWidth = 0x00080000;
    private const uint FieldPelsHeight = 0x00100000;

    private const int ChangeSuccessful = 0;
    private const uint UpdateRegistry = 0x00000001;

    public static IReadOnlyList<RawDisplay> Enumerate()
    {
        var results = new List<RawDisplay>();

        for (uint index = 0; ; index++)
        {
            var device = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(null, index, ref device, 0))
            {
                break;
            }

            if ((device.StateFlags & AttachedToDesktop) == 0)
            {
                continue;
            }

            if (!TryGetCurrentMode(device.DeviceName, out var mode))
            {
                continue;
            }

            results.Add(new RawDisplay(
                DeviceName: device.DeviceName,
                FriendlyName: FriendlyNameOf(device.DeviceName, device.DeviceString),
                IsPrimary: (device.StateFlags & PrimaryDevice) != 0,
                Width: (int)mode.dmPelsWidth,
                Height: (int)mode.dmPelsHeight,
                RefreshHz: (int)mode.dmDisplayFrequency));
        }

        return results;
    }

    /// <summary>
    /// Maior taxa de atualizacao disponivel <i>na resolucao informada</i>. Limitar a busca a
    /// resolucao atual evita sugerir mais Hz em troca de uma imagem menor, que ninguem pediu.
    /// </summary>
    public static int MaxRefreshAt(string deviceName, int width, int height)
    {
        var max = 0;

        for (var i = 0; ; i++)
        {
            var candidate = NewDevMode();
            if (!EnumDisplaySettings(deviceName, i, ref candidate))
            {
                break;
            }

            if (candidate.dmPelsWidth == width &&
                candidate.dmPelsHeight == height &&
                candidate.dmDisplayFrequency > max)
            {
                max = (int)candidate.dmDisplayFrequency;
            }
        }

        return max;
    }

    public static bool TryGetCurrentRefresh(string deviceName, out int width, out int height, out int refreshHz)
    {
        if (TryGetCurrentMode(deviceName, out var mode))
        {
            width = (int)mode.dmPelsWidth;
            height = (int)mode.dmPelsHeight;
            refreshHz = (int)mode.dmDisplayFrequency;
            return true;
        }

        width = height = refreshHz = 0;
        return false;
    }

    /// <summary>
    /// Troca a taxa de atualizacao mantendo a resolucao. Persiste no registro para
    /// sobreviver ao reinicio, que e o que o usuario espera de "arrumar o monitor".
    /// </summary>
    public static bool TrySetRefresh(string deviceName, int width, int height, int refreshHz)
    {
        var mode = NewDevMode();
        if (!EnumDisplaySettings(deviceName, EnumCurrentSettings, ref mode))
        {
            return false;
        }

        mode.dmPelsWidth = (uint)width;
        mode.dmPelsHeight = (uint)height;
        mode.dmDisplayFrequency = (uint)refreshHz;
        mode.dmFields = FieldPelsWidth | FieldPelsHeight | FieldDisplayFrequency;

        return ChangeDisplaySettingsEx(deviceName, ref mode, IntPtr.Zero, UpdateRegistry, IntPtr.Zero)
               == ChangeSuccessful;
    }

    private static bool TryGetCurrentMode(string deviceName, out DevMode mode)
    {
        mode = NewDevMode();
        return EnumDisplaySettings(deviceName, EnumCurrentSettings, ref mode);
    }

    private static DevMode NewDevMode() => new() { dmSize = (ushort)Marshal.SizeOf<DevMode>() };

    private static string FriendlyNameOf(string deviceName, string adapterName)
    {
        var monitor = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
        return EnumDisplayDevices(deviceName, 0, ref monitor, 0) && !string.IsNullOrWhiteSpace(monitor.DeviceString)
            ? monitor.DeviceString
            : adapterName;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DisplayDevice lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DevMode lpDevMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DevMode lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }
}
