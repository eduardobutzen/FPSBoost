using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Engine;

/// <summary>
/// Desfaz um snapshot replicando cada entrada de volta ao sistema.
/// A reversao e orientada a dados, nao a codigo: nao precisa saber qual otimizacao gerou a
/// entrada, so o tipo de recurso. Por isso um snapshot gravado por uma versao antiga do app
/// continua reversivel mesmo que aquela otimizacao tenha sido removida do catalogo.
/// </summary>
public static class SnapshotRestorer
{
    private static readonly Dictionary<RestoreKind, Action<RestoreEntry>> ExternalHandlers = [];

    /// <summary>
    /// Registra quem sabe desfazer um tipo de entrada que o Core nao conhece sozinho.
    /// O modulo de GPU usa isto para os perfis NVIDIA: assim a reversao continua sendo uma
    /// so, orientada a dados, sem o Core precisar depender do driver da NVIDIA.
    /// </summary>
    public static void RegisterHandler(RestoreKind kind, Action<RestoreEntry> handler) =>
        ExternalHandlers[kind] = handler;

    /// <summary>
    /// Reverte todas as entradas do snapshot, em ordem inversa a da aplicacao.
    /// Uma entrada que falha nao interrompe as outras: reverter 9 de 10 valores e muito
    /// melhor do que parar no primeiro erro e deixar o sistema pela metade.
    /// </summary>
    /// <returns>Mensagens das entradas que nao puderam ser revertidas.</returns>
    public static IReadOnlyList<string> Restore(TweakSnapshot snapshot)
    {
        var failures = new List<string>();

        foreach (var entry in snapshot.Entries.Reverse())
        {
            try
            {
                Restore(entry);
            }
            catch (Exception ex)
            {
                var message = $"{snapshot.TweakId} / {entry.Target}: {ex.Message}";
                AppLog.Error($"Falha ao reverter {message}", ex);
                failures.Add(message);
            }
        }

        return failures;
    }

    private static void Restore(RestoreEntry entry)
    {
        if (ExternalHandlers.TryGetValue(entry.Kind, out var handler))
        {
            handler(entry);
            return;
        }

        switch (entry.Kind)
        {
            case RestoreKind.RegistryValue:
                RegistryAction.Restore(entry);
                break;

            case RestoreKind.Service:
                ServiceAction.Restore(entry);
                break;

            case RestoreKind.PowerPlan:
                PowerPlanAction.Restore(entry);
                break;

            case RestoreKind.DisplayMode:
                DisplayAction.Restore(entry);
                break;

            case RestoreKind.File:
                RestoreFile(entry);
                break;

            case RestoreKind.NvidiaProfileSetting:
                // Sem o modulo de GPU carregado nao ha como desfazer; melhor falhar alto do
                // que dizer ao usuario que reverteu algo que continua aplicado.
                throw new InvalidOperationException(
                    "O modulo de GPU nao esta carregado, entao este perfil NVIDIA nao pode ser revertido.");

            default:
                AppLog.Warn($"Tipo de entrada desconhecido no snapshot: {entry.Kind}");
                break;
        }
    }

    private static void RestoreFile(RestoreEntry entry)
    {
        if (entry.DidNotExist)
        {
            // O arquivo foi criado pela otimizacao: reverter e remove-lo.
            if (File.Exists(entry.Target))
            {
                File.Delete(entry.Target);
            }

            return;
        }

        if (entry.BackupPath is null || !File.Exists(entry.BackupPath))
        {
            throw new FileNotFoundException($"Copia de seguranca ausente: {entry.BackupPath}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(entry.Target)!);
        File.Copy(entry.BackupPath, entry.Target, overwrite: true);
    }
}
