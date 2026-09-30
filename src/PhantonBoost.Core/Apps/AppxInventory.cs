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

    private static async Task<string?> RodarAsync(string comando, CancellationToken ct)
    {
        try
        {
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

            processo.Start();

            var saida = await processo.StandardOutput.ReadToEndAsync(ct);
            var erro = await processo.StandardError.ReadToEndAsync(ct);

            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(Paciencia);

            await processo.WaitForExitAsync(limite.Token);

            if (erro.Length > 0)
            {
                AppLog.Debug($"PowerShell reclamou: {erro.Trim()}");
            }

            return saida;
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel falar com o PowerShell.", ex);
            return null;
        }
    }

    private sealed record PacoteJson(string? Name, string? PackageFullName, string? InstallLocation);
}
