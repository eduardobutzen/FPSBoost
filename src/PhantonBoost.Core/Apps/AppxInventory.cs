using System.Diagnostics;
using System.Text;
using System.Text.Json;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Apps;

/// <param name="Name">Nome do pacote, como <c>Microsoft.BingNews</c>.</param>
/// <param name="FullName">Nome completo com versao e editor, que e o que o desinstalador exige.</param>
/// <param name="InstallLocation">Pasta do pacote, de onde sai o icone declarado no manifesto.</param>
public sealed record InstalledApp(string Name, string FullName, string InstallLocation);

/// <summary>
/// Lista e remove aplicativos da Microsoft Store (pacotes AppX/MSIX).
/// <para>
/// Passa pelo PowerShell em vez das APIs WinRT de proposito: usar WinRT exigiria fixar o
/// projeto numa versao especifica do SDK do Windows, e o ganho seria nenhum - a operacao
/// acontece uma vez, a pedido do usuario, e nao num laco quente.
/// </para>
/// <para>
/// Remove somente para o usuario atual. Tirar o pacote provisionado da maquina inteira
/// faria o app sumir tambem de contas que nunca pediram isso.
/// </para>
/// </summary>
public static class AppxInventory
{
    private static readonly TimeSpan Paciencia = TimeSpan.FromMinutes(2);

    public static async Task<IReadOnlyList<InstalledApp>> ListAsync(CancellationToken ct = default)
    {
        // O array e montado com @(...) e entregue por -InputObject, nao pelo pipe.
        // Dois motivos, ambos do Windows PowerShell 5.1, que e o que vem no Windows:
        // -AsArray so existe no PowerShell 7 e ali derruba o comando inteiro, e o pipe
        // desmonta a colecao, fazendo um resultado unico virar objeto em vez de lista.
        var saida = await RodarAsync(
            "$p = @(Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable } "
            + "| Select-Object Name, PackageFullName, InstallLocation); "
            + "ConvertTo-Json -InputObject $p -Compress",
            ct);

        if (string.IsNullOrWhiteSpace(saida))
        {
            return [];
        }

        try
        {
            var lidos = JsonSerializer.Deserialize<List<PacoteJson>>(saida) ?? [];

            return [.. lidos
                .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.PackageFullName))
                .Select(p => new InstalledApp(p.Name!, p.PackageFullName!, p.InstallLocation ?? string.Empty))];
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel ler a lista de aplicativos da Store.", ex);
            return [];
        }
    }

    /// <summary>Remove o pacote para o usuario atual. Devolve false quando falhou.</summary>
    public static async Task<bool> RemoveAsync(InstalledApp app, CancellationToken ct = default)
    {
        var saida = await RodarAsync(
            $"Remove-AppxPackage -Package '{Escapar(app.FullName)}' -ErrorAction Stop; 'ok'",
            ct);

        var certo = saida?.Contains("ok", StringComparison.Ordinal) == true;

        if (certo)
        {
            AppLog.Info($"Aplicativo removido: {app.Name}");
        }
        else
        {
            AppLog.Error($"Falha ao remover {app.Name}.", new InvalidOperationException(saida ?? "sem saida"));
        }

        return certo;
    }

    /// <summary>
    /// Aspas simples dentro de string do PowerShell se escapam dobrando. Nome de pacote
    /// nao costuma ter, mas o dado vem do sistema e nao de uma constante nossa.
    /// </summary>
    private static string Escapar(string valor) => valor.Replace("'", "''");

    /// <summary>
    /// Roda um comando no PowerShell e devolve a saida padrao.
    /// <para>
    /// <b>Os dois tubos sao lidos ao mesmo tempo, e isso nao e estilo.</b> Lendo a saida
    /// ate o fim antes de comecar a ler o erro, o processo filho enche o tubo de erro -
    /// que tem alguns poucos quilobytes - e fica bloqueado tentando escrever nele. Como
    /// ele nao avanca, nunca fecha a saida padrao, e a leitura da saida nunca termina.
    /// Os dois lados ficam esperando um ao outro, para sempre.
    /// </para>
    /// <para>
    /// Nao e hipotetico: cada remocao de pacote despeja uns tres quilobytes de CLIXML de
    /// progresso no tubo de erro, e listar os pacotes depois de remover varios manda
    /// JSON grande pela saida <i>e</i> CLIXML pelo erro ao mesmo tempo. Era o travamento
    /// de "Falando com o Windows..." que nao saia por nada.
    /// </para>
    /// <para>
    /// O prazo tambem passou a valer de verdade. Antes ele era criado <i>depois</i> das
    /// leituras e so cobria o <c>WaitForExitAsync</c> - justamente a parte que nunca
    /// trava. Um limite que nao cobre o trecho que pode travar e pior que nenhum: da a
    /// impressao de que o caso esta tratado.
    /// </para>
    /// </summary>
    internal static async Task<string?> RodarAsync(string comando, CancellationToken ct)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(Paciencia);

        using var processo = new Process
        {
            StartInfo = new ProcessStartInfo("powershell.exe")
            {
                // -NoProfile porque perfil de usuario pode imprimir banner e sujar a
                // saida JSON; -NonInteractive para nunca abrir pergunta na tela.
                // -EncodedCommand em vez de -Command: o script tem aspas, cifroes e
                // barras verticais, e passar isso como texto de linha de comando
                // depende de duas camadas de escape (a do Windows e a do PowerShell)
                // que discordam entre si. Em base64 nao ha o que escapar.
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand "
                            + Convert.ToBase64String(Encoding.Unicode.GetBytes(comando)),
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };

        try
        {
            processo.Start();

            // As duas leituras comecam juntas: e o que impede um tubo de encher
            // enquanto se espera o outro.
            var lendoSaida = processo.StandardOutput.ReadToEndAsync(limite.Token);
            var lendoErro = processo.StandardError.ReadToEndAsync(limite.Token);

            await Task.WhenAll(lendoSaida, lendoErro);
            await processo.WaitForExitAsync(limite.Token);

            var erro = await lendoErro;

            if (erro.Length > 0)
            {
                AppLog.Debug($"PowerShell reclamou: {erro.Trim()}");
            }

            return await lendoSaida;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            AppLog.Error(
                $"O PowerShell passou de {Paciencia.TotalSeconds:0} s e foi encerrado.",
                new TimeoutException(comando));

            Encerrar(processo);

            return null;
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel falar com o PowerShell.", ex);

            Encerrar(processo);

            return null;
        }
    }

    /// <summary>
    /// Mata o processo que nao terminou sozinho.
    /// <para>
    /// Soltar o <see cref="Process"/> sem matar nao encerra nada: sobraria um
    /// <c>powershell.exe</c> orfao segurando os tubos, e o proximo clique na tela
    /// abriria outro em cima dele.
    /// </para>
    /// </summary>
    private static void Encerrar(Process processo)
    {
        try
        {
            if (!processo.HasExited)
            {
                processo.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex)
        {
            // Nunca comecou, ja morreu, ou o Windows recusou. Nenhum dos tres e algo
            // que o usuario possa resolver, e a falha original ja foi registrada.
            AppLog.Debug($"Nao consegui encerrar o PowerShell: {ex.Message}");
        }
    }

    private sealed record PacoteJson(string? Name, string? PackageFullName, string? InstallLocation);
}
