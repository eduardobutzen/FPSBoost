using PhantonBoost.App.Services;
using Xunit;

namespace PhantonBoost.App.Tests;

/// <summary>
/// A decisao de elevar.
/// <para>
/// Nasceu de um defeito que so apareceu na maquina do cliente: com
/// <c>requireAdministrator</c> no manifesto, o Windows recusava iniciar o programa a
/// partir do instalador - que roda sem elevacao - e a instalacao terminava dizendo
/// "Parcialmente Bem-sucedida". A decisao foi para codigo justamente para poder ser
/// testada sem abrir janela de permissao.
/// </para>
/// </summary>
public sealed class ElevacaoTests
{
    /// <summary>Ja elevado: nao pede nada, nao relanca, segue para a janela.</summary>
    [Fact]
    public void Ja_elevado_segue_sem_relancar()
    {
        var pediu = false;

        var d = Elevacao.Garantir(() => true, () => { pediu = true; return true; });

        Assert.Equal(Elevacao.Decisao.Seguir, d);
        Assert.False(pediu);
    }

    /// <summary>Sem elevacao e com o usuario aceitando: a copia elevada assume.</summary>
    [Fact]
    public void Sem_elevacao_relanca_e_esta_instancia_termina()
    {
        var d = Elevacao.Garantir(() => false, () => true);

        Assert.Equal(Elevacao.Decisao.Relancado, d);
    }

    /// <summary>
    /// Recusa nao abre o painel.
    /// <para>
    /// Abrir uma tela em que nenhum botao funciona seria pior que nao abrir: o
    /// cliente tentaria otimizar e veria tudo falhar sem entender por que.
    /// </para>
    /// </summary>
    [Fact]
    public void Recusa_nao_vira_painel_sem_poderes()
    {
        var d = Elevacao.Garantir(() => false, () => false);

        Assert.Equal(Elevacao.Decisao.Recusado, d);
    }
}
