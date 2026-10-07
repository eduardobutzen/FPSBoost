using System.Diagnostics;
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

    // ------------------------------------------------------- conversa com o PowerShell

    /// <summary>Bem acima do buffer de tubo do Windows, que fica na casa dos poucos KB.</summary>
    private const int Linhas = 2000;

    /// <summary>
    /// Os dois tubos enchem ao mesmo tempo e a chamada termina.
    /// <para>
    /// Nasceu de um travamento real: depois de remover dezessete aplicativos, a tela de
    /// Debloat ficou presa em "Falando com o Windows..." e nao saia mais. O log mostrava
    /// as dezessete remocoes com sucesso e parava ali - o painel tinha morrido na hora de
    /// listar os pacotes de novo.
    /// </para>
    /// <para>
    /// A causa era ler um tubo ate o fim antes de comecar a ler o outro. O processo filho
    /// enche o tubo que ninguem esta lendo, para de avancar, e nunca fecha o primeiro: os
    /// dois lados esperam um ao outro para sempre. So morde quando a saida passa do
    /// tamanho do buffer, que e por isso que nenhum teste manual pegava.
    /// </para>
    /// <para>
    /// Com o codigo antigo este teste nao falha: ele <b>pendura</b> - conferido revertendo
    /// a correcao, e ele estourou os 60 segundos. Dai o limite de tempo explicito.
    /// </para>
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task Saida_e_erro_grandes_ao_mesmo_tempo_nao_travam()
    {
        // Escreve alternado nos dois tubos, para nenhum deles esvaziar sozinho.
        // As chaves sao simples: so o primeiro trecho e interpolado, e nos outros dois
        // dobrar a chave produziria duas chaves de verdade no script.
        var comando =
            $"1..{Linhas} | ForEach-Object {{ "
            + "[Console]::Out.WriteLine('saida ' + $_.ToString().PadLeft(60, '0')); "
            + "[Console]::Error.WriteLine('erro ' + $_.ToString().PadLeft(60, '0')) }";

        var relogio = Stopwatch.StartNew();
        var saida = await AppxInventory.RodarAsync(comando, CancellationToken.None);
        relogio.Stop();

        Assert.NotNull(saida);

        // Chegou inteira: nada de leitura cortada no meio por causa do tubo cheio.
        Assert.Equal(Linhas, saida!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);

        // Sem a correcao isto levaria os dois minutos do prazo, nao segundos.
        Assert.True(relogio.Elapsed < TimeSpan.FromSeconds(45), $"demorou {relogio.Elapsed}");
    }

    /// <summary>Saida curta, o caso de todo dia, continua funcionando.</summary>
    [Fact(Timeout = 60_000)]
    public async Task Comando_simples_devolve_a_saida()
    {
        var saida = await AppxInventory.RodarAsync("'ok'", CancellationToken.None);

        Assert.Contains("ok", saida);
    }

    /// <summary>
    /// Comando que explode devolve nulo em vez de lancar.
    /// <para>
    /// Quem chama trata nulo como "nao deu" e segue. Uma excecao escapando daqui subiria
    /// ate a tela e deixaria o <c>IsLoading</c> ligado - que e o mesmo travamento por
    /// outro caminho.
    /// </para>
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task Comando_que_falha_nao_lanca()
    {
        var saida = await AppxInventory.RodarAsync(
            "throw 'proposital'",
            CancellationToken.None);

        Assert.True(string.IsNullOrWhiteSpace(saida));
    }
}
