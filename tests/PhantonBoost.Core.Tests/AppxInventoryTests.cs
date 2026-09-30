using PhantonBoost.Core.Apps;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// Listagem dos aplicativos da Store. So leitura: <c>RemoveAsync</c> nao e chamado em
/// nenhum teste, porque removeria de verdade um aplicativo da maquina que roda a suite.
/// </summary>
public sealed class AppxInventoryTests
{
    /// <summary>
    /// Regressao de um defeito silencioso: a primeira versao usava
    /// <c>ConvertTo-Json -AsArray</c>, que existe no PowerShell 7 mas nao no Windows
    /// PowerShell 5.1 que vem no Windows. O parametro invalido derrubava o comando, a
    /// saida vinha vazia, e a aba simplesmente aparecia sem nenhum aplicativo - sem erro,
    /// sem log, sem sintoma que apontasse para a causa.
    /// </summary>
    [SkippableFact]
    public async Task Lista_os_aplicativos_instalados()
    {
        var apps = await AppxInventory.ListAsync();

        Skip.If(apps.Count == 0 && !OperatingSystem.IsWindowsVersionAtLeast(10),
            "Sem suporte a pacotes da Store neste sistema.");

        Assert.NotEmpty(apps);

        Assert.All(apps, app =>
        {
            Assert.False(string.IsNullOrWhiteSpace(app.Name));

            // O desinstalador exige o nome completo, com versao e editor; o nome curto
            // sozinho nao serve e a falha so apareceria na hora de remover.
            Assert.Contains('_', app.FullName);
            Assert.StartsWith(app.Name, app.FullName, StringComparison.OrdinalIgnoreCase);
        });
    }

    [SkippableFact]
    public async Task O_Windows_considera_removivel_ate_o_que_o_painel_nunca_deve_oferecer()
    {
        var apps = await AppxInventory.ListAsync();

        Skip.If(apps.Count == 0, "Sem pacotes para conferir.");

        // Documenta por que existe uma lista de permissao: esta consulta, sozinha, e um
        // filtro inutil. Se um dia a Microsoft passar a marcar estes como nao removiveis,
        // o teste falha e o catalogo pode ser revisto.
        var criticos = new[] { "Microsoft.WindowsStore", "Microsoft.MicrosoftEdge.Stable" };
        var presentes = apps.Select(a => a.Name).Intersect(criticos, StringComparer.OrdinalIgnoreCase);

        Assert.NotEmpty(presentes);
    }
}
