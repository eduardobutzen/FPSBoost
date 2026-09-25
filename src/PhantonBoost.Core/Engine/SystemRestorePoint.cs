using System.Management;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Engine;

/// <param name="Created">Se o Windows realmente criou o ponto.</param>
/// <param name="Note">Explicacao para o usuario quando nao criou.</param>
public sealed record RestorePointResult(bool Created, string? Note = null);

/// <summary>
/// Ponto de restauracao do Windows, criado antes de aplicar otimizacoes de risco.
/// E uma rede de seguranca ADICIONAL: quem realmente desfaz o trabalho do painel e o
/// snapshot proprio, que e preciso e nao depende da Protecao do Sistema estar ligada.
/// </summary>
public static class SystemRestorePoint
{
    private const uint ApplicationInstall = 0;
    private const uint BeginSystemChange = 100;

    public static RestorePointResult Create(string description)
    {
        if (!IsProtectionEnabled())
        {
            const string note = "A Protecao do Sistema esta desligada no Windows, entao nenhum ponto de "
                                + "restauracao pode ser criado. As otimizacoes continuam reversiveis pelo "
                                + "historico do painel.";
            AppLog.Warn(note);
            return new RestorePointResult(false, note);
        }

        try
        {
            using var restore = new ManagementClass(@"\\.\root\default", "SystemRestore", null);
            using var parameters = restore.GetMethodParameters("CreateRestorePoint");

            parameters["Description"] = description;
            parameters["RestorePointType"] = ApplicationInstall;
            parameters["EventType"] = BeginSystemChange;

            using var result = restore.InvokeMethod("CreateRestorePoint", parameters, null);
            var code = Convert.ToUInt32(result?["ReturnValue"] ?? 1u);

            if (code == 0)
            {
                AppLog.Info($"Ponto de restauracao criado: {description}");
                return new RestorePointResult(true);
            }

            // 1058 aparece quando o Windows recusa por ja existir um ponto recente:
            // por padrao ele so cria um a cada 24 horas.
            var note = code == 1058
                ? "O Windows recusou criar outro ponto de restauracao porque ja existe um das ultimas "
                  + "24 horas. As otimizacoes continuam reversiveis pelo historico do painel."
                : $"O Windows nao criou o ponto de restauracao (codigo {code}). As otimizacoes continuam "
                  + "reversiveis pelo historico do painel.";

            AppLog.Warn(note);
            return new RestorePointResult(false, note);
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao criar ponto de restauracao.", ex);
            return new RestorePointResult(false,
                $"Nao foi possivel criar o ponto de restauracao ({ex.Message}). As otimizacoes continuam "
                + "reversiveis pelo historico do painel.");
        }
    }

    /// <summary>
    /// Checa se a Protecao do Sistema esta ativa em alguma unidade. Sem isso, a chamada de
    /// criacao falha de um jeito pouco informativo, e o usuario merece saber o motivo real.
    /// </summary>
    private static bool IsProtectionEnabled()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                new ManagementScope(@"\\.\root\default"),
                new ObjectQuery("SELECT * FROM SystemRestoreConfig"));

            using var results = searcher.Get();
            return results.Count > 0;
        }
        catch (Exception ex)
        {
            AppLog.Debug($"SystemRestoreConfig indisponivel: {ex.Message}");
            return false;
        }
    }
}
