using PhantonBoost.App.Services;
using Xunit;

namespace PhantonBoost.App.Tests;

/// <summary>
/// A regra que decide se o botao de atualizar aparece.
/// <para>
/// Vale testar porque as duas formas de errar sao ruins e nenhuma das duas da erro: se
/// comparar a menos, o cliente nunca ve atualizacao nenhuma e continua baixando pelo
/// site; se comparar a mais, o painel convida a instalar a versao que ja esta rodando,
/// e o botao volta depois de reiniciar - para sempre.
/// </para>
/// </summary>
public class AtualizadorTests
{
    [Theory]
    // O caso que motivou a normalizacao: o servidor guarda "1.2.0", com tres partes, e
    // o Assembly sempre tem quatro. Comparados crus, 1.2.0 < 1.2.0.0 e a atualizacao
    // some sem deixar rastro.
    [InlineData("1.2.0", "1.2.0.0", false)]
    [InlineData("1.2.1", "1.2.0.0", true)]
    [InlineData("1.1.0", "1.2.0.0", false)]
    [InlineData("2.0.0", "1.9.9.0", true)]
    [InlineData("1.10.0", "1.9.0.0", true)]
    public void Compara_anunciada_com_a_que_esta_rodando(string anunciada, string atual, bool espera)
    {
        Assert.Equal(espera, Atualizador.EhMaisNova(anunciada, Version.Parse(atual)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ultima")]
    [InlineData("1.2.0-beta")]
    public void Versao_que_nao_da_para_ler_nao_vira_atualizacao(string anunciada)
    {
        // Preferir nao mostrar nada a mostrar um botao que leva a lugar nenhum: o
        // servidor pode um dia publicar um rotulo que este app nao entende.
        Assert.False(Atualizador.EhMaisNova(anunciada, new Version(1, 0, 0, 0)));
    }
}
