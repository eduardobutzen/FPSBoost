using System.Diagnostics;
using System.Text;

namespace PhantonBoost.Core.Infrastructure;

public enum LogLevel { Debug, Info, Warn, Error }

/// <summary>
/// Log em arquivo, um por dia. Serve tanto para diagnostico quanto para suporte:
/// quando o usuario diz "o app quebrou meu PC", o log mostra exatamente o que foi tocado.
/// </summary>
public static class AppLog
{
    private static readonly Lock Gate = new();

    public static void Debug(string message) => Write(LogLevel.Debug, message);

    public static void Info(string message) => Write(LogLevel.Info, message);

    public static void Warn(string message) => Write(LogLevel.Warn, message);

    public static void Error(string message, Exception? ex = null) =>
        Write(LogLevel.Error, ex is null ? message : $"{message} :: {ex}");

    private static void Write(LogLevel level, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level,-5}] {message}";
        Trace.WriteLine(line);

        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppPaths.Logs);
                var file = Path.Combine(AppPaths.Logs, $"fpsboost-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Log nunca pode derrubar o app.
        }
    }
}
