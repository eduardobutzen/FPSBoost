using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Actions;

/// <summary>
/// Edicao de arquivos de configuracao de jogo com copia de seguranca.
/// A copia e feita antes da escrita e o caminho dela vai para o snapshot, entao desfazer
/// e devolver o arquivo original byte a byte - nao tentar reverter cada linha na mao.
/// </summary>
public static class GameConfigFile
{
    /// <summary>
    /// Guarda uma copia do arquivo e devolve a entrada de reversao.
    /// Arquivo que ainda nao existe gera entrada sem copia: desfazer sera apaga-lo.
    /// </summary>
    public static RestoreEntry Backup(string path, string tweakId)
    {
        if (!File.Exists(path))
        {
            return new RestoreEntry(RestoreKind.File, path, PreviousValue: null, ValueType: "GameConfig");
        }

        Directory.CreateDirectory(AppPaths.Backups);

        var backupName = $"{tweakId}_{DateTime.Now:yyyyMMdd-HHmmss-fff}_{Path.GetFileName(path)}";
        var backupPath = Path.Combine(AppPaths.Backups, backupName);

        File.Copy(path, backupPath, overwrite: true);
        AppLog.Info($"Copia de seguranca: {path} -> {backupName}");

        return new RestoreEntry(
            Kind: RestoreKind.File,
            Target: path,
            PreviousValue: backupName,
            ValueType: "GameConfig",
            BackupPath: backupPath);
    }

    /// <summary>
    /// Escreve o arquivo sem deixar estado intermediario. Configuracao de jogo truncada
    /// pela metade e pior do que configuracao nao otimizada.
    /// </summary>
    public static void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var temp = path + ".fpsboost.tmp";
        File.WriteAllText(temp, content);
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>
    /// Alguns jogos e lancadores reescrevem a configuracao ao fechar, desfazendo em silencio
    /// o que o painel gravou. Por isso a checagem existe: melhor recusar e explicar do que
    /// dizer que aplicou algo que vai ser sobrescrito no proximo fechamento.
    /// </summary>
    public static bool IsProcessRunning(params string[] processNames) =>
        processNames.Any(name =>
            System.Diagnostics.Process.GetProcessesByName(name).Length > 0);
}
