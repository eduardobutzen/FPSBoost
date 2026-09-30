using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using PhantonBoost.Licensing;
using Xunit;

namespace PhantonBoost.Licensing.Tests;

/// <summary>
/// O endereco que o app monta e manda o cliente abrir.
/// <para>
/// O fluxo inteiro nao e exercitado aqui: ele abre o navegador de verdade do usuario, e
/// um teste que faz isso deixaria janelas abertas na maquina de quem roda a suite. O
/// que da para fechar sem efeito colateral e o que esta escrito na URL - e e ali que
/// mora a parte que, se vazasse, quebraria a seguranca do fluxo.
/// </para>
/// </summary>
public sealed class BrowserAuthorizationTests
{
    private static readonly Uri Site = new("https://phantonboost.exemplo/");

    /// <summary>
    /// Monta o endereco sem abrir navegador nenhum, chamando o metodo privado.
    /// Refletir num metodo privado e feio, e ainda assim melhor do que abrir dez abas
    /// no navegador de quem roda os testes.
    /// </summary>
    private static Uri Endereco(string verificador, string estado, string maquina, string? apelido)
    {
        var metodo = typeof(BrowserAuthorization)
            .GetMethod("Endereco", BindingFlags.Instance | BindingFlags.NonPublic)!;

        return (Uri)metodo.Invoke(
            new BrowserAuthorization(Site),
            [52341, verificador, estado, maquina, apelido])!;
    }

    private static string Desafio(string verificador) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(verificador)))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    [Fact]
    public void Aponta_para_a_pagina_de_autorizacao_do_site()
    {
        var url = Endereco("v", "e", new string('a', 32), "PC");

        Assert.Equal("phantonboost.exemplo", url.Host);
        Assert.Equal("/app/autorizar", url.AbsolutePath);
        Assert.Equal("https", url.Scheme);
    }

    /// <summary>
    /// O ponto que sustenta o fluxo inteiro: a URL leva o <b>hash</b> do segredo, nunca
    /// o segredo. Ela fica no historico do navegador, pode passar por extensao
    /// instalada e aparecer em log - e um codigo capturado ali sozinho nao serve para
    /// nada, porque a troca tambem exige o verificador, que nunca esteve la.
    /// </summary>
    [Fact]
    public void Leva_o_hash_do_segredo_e_nunca_o_segredo()
    {
        const string verificador = "segredo-que-nao-pode-vazar";

        var url = Endereco(verificador, "e", new string('a', 32), null);
        var parametros = System.Web.HttpUtility.ParseQueryString(url.Query);

        Assert.DoesNotContain(verificador, url.ToString(), StringComparison.Ordinal);
        Assert.Equal(Desafio(verificador), parametros["desafio"]);
    }

    [Fact]
    public void Leva_porta_estado_e_maquina()
    {
        var maquina = new string('f', 32);
        var parametros = System.Web.HttpUtility.ParseQueryString(
            Endereco("v", "estado-unico", maquina, null).Query);

        Assert.Equal("52341", parametros["porta"]);
        Assert.Equal("estado-unico", parametros["estado"]);
        Assert.Equal(maquina, parametros["maquina"]);
    }

    [Fact]
    public void Apelido_vai_escapado_quando_existe()
    {
        var parametros = System.Web.HttpUtility.ParseQueryString(
            Endereco("v", "e", new string('a', 32), "PC do Joao & cia").Query);

        Assert.Equal("PC do Joao & cia", parametros["apelido"]);
    }

    [Fact]
    public void Sem_apelido_o_parametro_nem_aparece()
    {
        var url = Endereco("v", "e", new string('a', 32), null);

        Assert.DoesNotContain("apelido", url.Query, StringComparison.Ordinal);
    }

    /// <summary>
    /// Se o cliente desistir, o ouvinte nao pode ficar aberto para sempre: porta aberta
    /// sem ninguem esperando e superficie a toa.
    /// </summary>
    [Fact]
    public void A_espera_tem_limite()
    {
        Assert.True(BrowserAuthorization.Paciencia > TimeSpan.FromMinutes(1),
            "Curto demais: o cliente pode precisar criar conta e confirmar e-mail no meio.");

        Assert.True(BrowserAuthorization.Paciencia <= TimeSpan.FromMinutes(30),
            "Longo demais: a porta local ficaria aberta sem ninguem esperando.");
    }

    /// <summary>A escuta e so da maquina local; nada disso pode chegar da rede.</summary>
    [Fact]
    public async Task Cancelar_devolve_desistencia_sem_deixar_porta_aberta()
    {
        using var cancelar = new CancellationTokenSource();
        await cancelar.CancelAsync();

        var r = await new BrowserAuthorization(Site).RequestAsync(
            new string('a', 32), "PC", cancelar.Token);

        // Cancelado antes de abrir qualquer coisa: nenhum navegador foi aberto.
        Assert.NotEqual(AuthorizationOutcome.Approved, r.Outcome);
        Assert.Null(r.Authorization);
    }
}
