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
            // O maior numero de sequencia antes de pedir. E com ele que se confere depois
            // se algo realmente nasceu - ver o comentario do `code == 0` abaixo.
            var antes = UltimaSequencia();

            using var restore = new ManagementClass(@"\\.\root\default", "SystemRestore", null);
            using var parameters = restore.GetMethodParameters("CreateRestorePoint");

            parameters["Description"] = description;
            parameters["RestorePointType"] = ApplicationInstall;
            parameters["EventType"] = BeginSystemChange;

            using var result = restore.InvokeMethod("CreateRestorePoint", parameters, null);
            var code = Convert.ToUInt32(result?["ReturnValue"] ?? 1u);

            if (code == 0)
            {
                /*
                 * Codigo zero nao significa que o ponto existe.
                 *
                 * O Windows limita a criacao a um ponto a cada 24 horas, e quando recusa
                 * por esse motivo ele as vezes devolve 1058 - tratado abaixo - mas as
                 * vezes devolve ZERO e simplesmente nao cria nada, registrando no log de
                 * eventos um 8216 "ignorando criacao". Foi o que aconteceu nesta maquina:
                 * o painel anotou "ponto criado" duas vezes, e o Windows anotou "ignorado"
                 * nos mesmos segundos.
                 *
                 * Acreditar no codigo de retorno aqui e o pior defeito possivel nesta
                 * classe: ela existe para ser a rede de seguranca de tweaks de risco, e
                 * uma rede que o usuario acredita ter e nao tem e pior que nenhuma - ele
                 * aplica coisas que nao aplicaria.
                 */
                if (UltimaSequencia() <= antes)
                {
                    const string ignorado =
                        "O Windows aceitou o pedido mas nao criou o ponto de restauracao - ele so cria "
                        + "um a cada 24 horas, e ja existe um recente. As otimizacoes continuam "
                        + "reversiveis pelo historico do painel.";

                    AppLog.Warn($"{ignorado} (pedido: {description})");
                    return new RestorePointResult(false, ignorado);
                }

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

    /// <summary>Espaco livre no disco do Windows, ou nulo quando nao da para medir.</summary>
    private static long? EspacoLivreNoSistema()
    {
        try
        {
            var raiz = Path.GetPathRoot(Environment.SystemDirectory);

            return raiz is null ? null : new DriveInfo(raiz).AvailableFreeSpace;
        }
        catch (Exception ex)
        {
            // Nao da para medir: deixa seguir. Recusar a restauracao por nao conseguir
            // ler o disco seria trocar um problema raro por um bloqueio certo.
            AppLog.Debug($"Nao consegui medir o espaco livre: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// O maior numero de sequencia que existe agora, ou zero quando nao ha nenhum.
    /// <para>
    /// Compara-se sequencia, e nao descricao: duas aplicacoes seguidas do mesmo perfil
    /// pedem pontos com texto identico, e procurar pelo texto acharia o da vez anterior
    /// e daria o pedido por atendido.
    /// </para>
    /// </summary>
    private static int UltimaSequencia()
    {
        try
        {
            return List().Select(p => p.Sequence).DefaultIfEmpty(0).Max();
        }
        catch (Exception ex)
        {
            /*
             * Zero quando nao da para ler, e isso erra para o lado seguro nas duas
             * pontas: se falhar na leitura de antes, a conferencia de depois passa e o
             * ponto e dado por criado; se falhar na de depois, o ponto e dado por nao
             * criado. A segunda e a que importa - avisar que nao ha rede quando talvez
             * haja faz o usuario ser mais cauteloso, e o contrario faz ele confiar no
             * que nao existe.
             */
            AppLog.Debug($"Nao consegui ler a sequencia dos pontos: {ex.Message}");
            return 0;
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
    /// <summary>
    /// Espaco livre minimo para tentar restaurar.
    /// <para>
    /// O Windows nao avisa antes: ele aceita o pedido, reinicia a maquina, tenta, falha
    /// e so entao registra o 8205 "nao havia espaco livre suficiente". Aconteceu numa
    /// maquina com 2,9 GB livres de 237 GB - o usuario reiniciou, esperou, e voltou para
    /// um sistema inalterado com um erro na tela.
    /// </para>
    /// <para>
    /// Quinze gigabytes e um piso com folga: a restauracao precisa reescrever arquivos de
    /// sistema e ainda manter o ponto de "desfazer" que o proprio Windows cria antes de
    /// comecar. Preferir recusar cedo a reiniciar o PC de alguem para nada.
    /// </para>
    /// </summary>
    private const long EspacoMinimoParaRestaurar = 15L * 1024 * 1024 * 1024;

    public static RestorePointResult Restore(int sequence)
    {
        if (EspacoLivreNoSistema() is { } livre && livre < EspacoMinimoParaRestaurar)
        {
            var nota =
                $"So ha {livre / 1024.0 / 1024 / 1024:0.#} GB livres no disco do Windows, e a restauracao "
                + $"precisa de pelo menos {EspacoMinimoParaRestaurar / 1024 / 1024 / 1024} GB para concluir. "
                + "Se tentar assim, o PC reinicia, a restauracao falha no meio e nada volta ao normal. "
                + "Libere espaco primeiro - ou use o historico do painel, que desfaz as otimizacoes sem "
                + "reiniciar e sem precisar de espaco.";

            AppLog.Warn($"Restauracao recusada por falta de espaco: {livre} bytes livres.");

            return new RestorePointResult(false, nota);
        }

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
