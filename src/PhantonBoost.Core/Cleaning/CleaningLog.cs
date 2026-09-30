using System.Text.Json;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Cleaning;

/// <param name="When">Quando a ultima limpeza terminou, em horario local.</param>
public sealed record CleaningRun(DateTimeOffset When, long BytesFreed, int FilesDeleted);

/// <summary>
/// Guarda quando foi a ultima faxina e quanto ela rendeu.
/// <para>
/// A aba precisa disso por um motivo pratico: limpar de novo logo depois nao devolve
/// quase nada, e sem a data o usuario repete a operacao achando que ela falhou.
/// </para>
/// </summary>
public static class CleaningLog
{
    private static readonly string Arquivo = Path.Combine(AppPaths.Root, "limpezas.json");

    public static CleaningRun? Last()
    {
        try
        {
            return File.Exists(Arquivo)
                ? JsonSerializer.Deserialize<CleaningRun>(File.ReadAllText(Arquivo))
                : null;
        }
        catch (Exception ex)
        {
            // Arquivo corrompido nao pode impedir a aba de abrir: vale menos que o resto.
            AppLog.Debug($"Registro de limpezas ilegivel: {ex.Message}");
            return null;
        }
    }

    public static void Save(CleaningRun run)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Root);
            File.WriteAllText(Arquivo, JsonSerializer.Serialize(run));
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel registrar a limpeza.", ex);
        }
    }
}
