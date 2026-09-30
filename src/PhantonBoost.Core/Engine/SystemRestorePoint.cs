using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Engine;

/// <param name="Created">Se o Windows realmente criou o ponto.</param>
/// <param name="Note">Explicacao para o usuario quando nao criou.</param>
public sealed record RestorePointResult(bool Created, string? Note = null);

/// <param name="Sequence">Numero que o Windows usa para identificar o ponto.</param>
/// <param name="Type">
/// Codigo cru do Windows. Guardado junto porque a lista de tipos documentada esta
/// incompleta - esta maquina tem um ponto de tipo 17, que nao consta em lugar nenhum da
/// documentacao oficial - e inventar um rotulo para um numero desconhecido seria mentir
/// para o usuario.
/// </param>
public sealed record RestorePointInfo(int Sequence, string Description, DateTime CreatedAt, uint Type)
{
    /// <summary>Pontos que o proprio painel criou levam o nome dele na descricao.</summary>
    public bool FromPanel => Description.StartsWith("PhantonBoost", StringComparison.OrdinalIgnoreCase);

    public string Kind => FromPanel ? "PhantonBoost" : Type switch
    {
        0 => "instalacao",
        1 => "desinstalacao",
        10 => "driver",
        12 => "configuracao",
        13 => "cancelado",
        _ => "windows"
    };
}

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
    /// Lista os pontos existentes, do mais recente para o mais antigo.
    /// <para>
    /// Exige elevacao: sem ela a consulta nao falha, apenas devolve lista vazia - foi
    /// medido nesta maquina. O painel roda elevado, mas quem chamar daqui de fora sem
    /// privilegio vai achar que nao ha nenhum ponto.
    /// </para>
    /// </summary>
    public static IReadOnlyList<RestorePointInfo> List()
    {
        try
        {
            using var busca = new ManagementObjectSearcher(
                new ManagementScope(@"\\.\root\default"),
                new ObjectQuery("SELECT * FROM SystemRestore"));

            using var resultados = busca.Get();

            var pontos = new List<RestorePointInfo>();

            foreach (var item in resultados.Cast<ManagementObject>())
            {
                using (item)
                {
                    pontos.Add(new RestorePointInfo(
                        Convert.ToInt32(item["SequenceNumber"], CultureInfo.InvariantCulture),
                        item["Description"]?.ToString() ?? "(sem descricao)",
                        Data(item["CreationTime"]?.ToString()),
                        Convert.ToUInt32(item["RestorePointType"] ?? 0u, CultureInfo.InvariantCulture)));
                }
            }

            return [.. pontos.OrderByDescending(p => p.CreatedAt)];
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel listar os pontos de restauracao.", ex);
            return [];
        }
    }

    /// <summary>Remove um ponto. Devolve false quando o Windows recusou.</summary>
    public static bool Delete(int sequence)
    {
        try
        {
            var codigo = SRRemoveRestorePoint(sequence);

            if (codigo == 0)
            {
                AppLog.Info($"Ponto de restauracao {sequence} removido.");
                return true;
            }

            AppLog.Warn($"O Windows recusou remover o ponto {sequence} (codigo {codigo}).");
            return false;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Falha ao remover o ponto {sequence}.", ex);
            return false;
        }
    }

    /// <summary>
    /// Agenda a volta do sistema para um ponto. <b>Nao restaura na hora</b>: o Windows so
    /// conclui a operacao durante a reinicializacao, e por isso quem chama precisa avisar
    /// o usuario de que a maquina vai reiniciar - marcada e nao reiniciar deixa a volta
    /// pendente para o proximo boot.
    /// </summary>
    public static RestorePointResult Restore(int sequence)
    {
        try
        {
            using var restore = new ManagementClass(@"\\.\root\default", "SystemRestore", null);
            using var parametros = restore.GetMethodParameters("Restore");

            parametros["SequenceNumber"] = sequence;

            using var resultado = restore.InvokeMethod("Restore", parametros, null);
            var codigo = Convert.ToUInt32(resultado?["ReturnValue"] ?? 1u, CultureInfo.InvariantCulture);

            if (codigo == 0)
            {
                AppLog.Warn($"Restauracao para o ponto {sequence} agendada; falta reiniciar.");
                return new RestorePointResult(true);
            }

            var nota = $"O Windows recusou a restauracao (codigo {codigo}).";
            AppLog.Error(nota, new InvalidOperationException(nota));

            return new RestorePointResult(false, nota);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Falha ao restaurar o ponto {sequence}.", ex);
            return new RestorePointResult(false, $"Nao foi possivel iniciar a restauracao ({ex.Message}).");
        }
    }

    /// <summary>
    /// O WMI devolve a data no formato DMTF (aaaaMMddHHmmss.ffffff-fff), que nenhum
    /// Parse comum entende.
    /// </summary>
    private static DateTime Data(string? dmtf)
    {
        if (string.IsNullOrWhiteSpace(dmtf))
        {
            return DateTime.MinValue;
        }

        try
        {
            return ManagementDateTimeConverter.ToDateTime(dmtf);
        }
        catch (Exception)
        {
            return DateTime.MinValue;
        }
    }

    [DllImport("srclient.dll", SetLastError = true)]
    private static extern int SRRemoveRestorePoint(int index);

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
