namespace PhantonBoost.Core.Infrastructure;

/// <summary>
/// Pastas de trabalho do app. Ficam em ProgramData (nao em AppData do usuario) porque
/// o painel roda elevado e os snapshots precisam sobreviver a troca de usuario do Windows.
/// </summary>
public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "PhantonBoost");

    /// <summary>Estado anterior de cada otimizacao aplicada. Nunca apagar automaticamente.</summary>
    public static string Snapshots { get; } = Path.Combine(Root, "snapshots");

    /// <summary>Copias dos arquivos de configuracao dos jogos antes de qualquer edicao.</summary>
    public static string Backups { get; } = Path.Combine(Root, "backups");

    public static string Logs { get; } = Path.Combine(Root, "logs");

    /// <summary>Resultados de benchmark (antes/depois) para a tela de comparacao.</summary>
    public static string Benchmarks { get; } = Path.Combine(Root, "benchmarks");

    public static void EnsureCreated()
    {
        foreach (var dir in new[] { Root, Snapshots, Backups, Logs, Benchmarks })
        {
            Directory.CreateDirectory(dir);
        }
    }
}
