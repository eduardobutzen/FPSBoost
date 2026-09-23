using System.Runtime.InteropServices;

namespace FPSBoost.Hardware.Native;

/// <summary>
/// Enumeracao de monitores e modos de video via user32. Nao usamos WMI aqui porque
/// Win32_VideoController reporta a taxa do adaptador, nao a real de cada monitor.
/// </summary>
internal static class DisplayApi
{
    private const int EnumCurrentSettings = -1;
    private const uint DisplayDeviceAttachedToDesktop = 0x00000001;
    private const uint DisplayDevicePrimaryDevice = 0x00000004;

    public static IReadOnlyList<DisplayInfo> Enumerate()
    {
        var results = new List<DisplayInfo>();

        for (uint index = 0; ; index++)
        {
            var device = new DisplayDevice { cb = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(null, index, ref device, 0))
            {
                break;
            }

            if ((device.StateFlags & DisplayDeviceAttachedToDesktop) == 0)
            {
                continue;
            }

            var current = new DevMode { dmSize = (ushort)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(device.DeviceName, EnumCurrentSettings, ref current))
            {
                continue;
            }

            results.Add(new DisplayInfo(
                DeviceName: device.DeviceName,
                FriendlyName: FriendlyNameOf(device.DeviceName, device.DeviceString),
                IsPrimary: (device.StateFlags & DisplayDevicePrimaryDevice) != 0,
                Width: (int)current.dmPelsWidth,
                Height: (int)current.dmPelsHeight,
                CurrentRefreshHz: (int)current.dmDisplayFrequency,
                MaxRefreshHz: MaxRefreshAt(device.DeviceName, current.dmPelsWidth, current.dmPelsHeight)));
        }

        return results;
    }

    /// <summary>
    /// Maior taxa de atualizacao disponivel <i>na resolucao atual</i>. Comparar com a taxa
    /// em uso revela o classico "monitor 144 Hz travado em 60 Hz" sem sugerir que o usuario
    /// troque de resolucao para conseguir mais Hz.
    /// </summary>
    private static int MaxRefreshAt(string deviceName, uint width, uint height)
    {
        var max = 0;

        for (var mode = 0; ; mode++)
        {
            var candidate = new DevMode { dmSize = (ushort)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(deviceName, mode, ref candidate))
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

    /// <summary>Nome do monitor para a UI. DeviceString e o nome do adaptador, que serve de fallback.</summary>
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
