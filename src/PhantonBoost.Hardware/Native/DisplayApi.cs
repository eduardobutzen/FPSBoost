using PhantonBoost.Core.Native;

namespace PhantonBoost.Hardware.Native;

/// <summary>
/// Adapta o interop de video do Core para o modelo de diagnostico, acrescentando
/// a maior taxa disponivel em cada monitor.
/// </summary>
internal static class DisplayApi
{
    public static IReadOnlyList<DisplayInfo> Enumerate() =>
        DisplayInterop.Enumerate()
            .Select(d => new DisplayInfo(
                DeviceName: d.DeviceName,
                FriendlyName: d.FriendlyName,
                IsPrimary: d.IsPrimary,
                Width: d.Width,
                Height: d.Height,
                CurrentRefreshHz: d.RefreshHz,
                MaxRefreshHz: DisplayInterop.MaxRefreshAt(d.DeviceName, d.Width, d.Height)))
            .ToList();
}
