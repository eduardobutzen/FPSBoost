using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Native;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Actions;

/// <summary>
/// Coloca cada monitor na maior taxa de atualizacao que ele suporta na resolucao atual.
/// </summary>
public static class DisplayAction
{
    public static TweakState Detect()
    {
        var displays = DisplayInterop.Enumerate();

        if (displays.Count == 0)
        {
            return TweakState.Unknown;
        }

        var belowMax = displays.Count(d =>
            DisplayInterop.MaxRefreshAt(d.DeviceName, d.Width, d.Height) > d.RefreshHz + 1);

        return belowMax == 0 ? TweakState.Applied
            : belowMax == displays.Count ? TweakState.NotApplied
            : TweakState.Partial;
    }

    public static IReadOnlyList<RestoreEntry> Apply()
    {
        var entries = new List<RestoreEntry>();

        foreach (var display in DisplayInterop.Enumerate())
        {
            var max = DisplayInterop.MaxRefreshAt(display.DeviceName, display.Width, display.Height);

            if (max <= display.RefreshHz + 1)
            {
                continue;
            }

            // Estado anterior completo: resolucao junto da taxa, para que a reversao nao
            // dependa de a resolucao continuar a mesma la na frente.
            var entry = new RestoreEntry(
                Kind: RestoreKind.DisplayMode,
                Target: display.DeviceName,
                PreviousValue: $"{display.Width}x{display.Height}@{display.RefreshHz}",
                ValueType: "DisplayMode");

            if (!DisplayInterop.TrySetRefresh(display.DeviceName, display.Width, display.Height, max))
            {
                AppLog.Warn($"Monitor {display.DeviceName} recusou {max} Hz; mantido em {display.RefreshHz} Hz.");
                continue;
            }

            AppLog.Info($"Monitor {display.DeviceName}: {display.RefreshHz} Hz -> {max} Hz.");
            entries.Add(entry);
        }

        return entries;
    }

    public static void Restore(RestoreEntry entry)
    {
        if (!TryParseMode(entry.PreviousValue, out var width, out var height, out var hz))
        {
            AppLog.Warn($"Modo de video ilegivel no snapshot, ignorado: {entry.PreviousValue}");
            return;
        }

        DisplayInterop.TrySetRefresh(entry.Target, width, height, hz);
    }

    private static bool TryParseMode(string? raw, out int width, out int height, out int hz)
    {
        width = height = hz = 0;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var parts = raw.Split('@');
        if (parts.Length != 2 || !int.TryParse(parts[1], out hz))
        {
            return false;
        }

        var size = parts[0].Split('x');
        return size.Length == 2 && int.TryParse(size[0], out width) && int.TryParse(size[1], out height);
    }
}
