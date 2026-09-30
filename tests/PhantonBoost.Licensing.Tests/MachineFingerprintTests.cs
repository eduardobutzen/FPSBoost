using PhantonBoost.Licensing;
using Xunit;

namespace PhantonBoost.Licensing.Tests;

/// <summary>
/// A impressao digital vincula a licenca a uma maquina. Se ela mudar sozinha, o cliente
/// perde a ativacao sem motivo; se ela colidir entre maquinas diferentes, uma licenca
/// vira licenca de todo mundo.
/// </summary>
public sealed class MachineFingerprintTests
{
    [Fact]
    public void E_estavel_entre_leituras()
    {
        // Se variasse, o app gastaria uma vaga de maquina a cada abertura e em dois
        // dias o cliente estaria sem poder ativar.
        var leituras = Enumerable.Range(0, 20).Select(_ => MachineFingerprint.Current()).Distinct().ToList();

        Assert.Single(leituras);
    }

    [Fact]
    public void Tem_o_formato_esperado()
    {
        var impressao = MachineFingerprint.Current();

        Assert.Equal(32, impressao.Length);
        Assert.Matches("^[0-9a-f]{32}$", impressao);
    }

    /// <summary>
    /// O valor enviado e um hash. Se algum identificador original vazasse inteiro para
    /// dentro dele, o servidor passaria a guardar dado de hardware do cliente sem
    /// necessidade nenhuma.
    /// </summary>
    [Fact]
    public void Nao_carrega_identificador_em_claro()
    {
        var impressao = MachineFingerprint.Current();

        Assert.DoesNotContain("-", impressao);
        Assert.DoesNotContain(Environment.MachineName, impressao, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Nesta maquina o UUID da placa e o serial da BIOS sao inuteis - foi o que a
    /// medicao mostrou antes deste codigo existir. O MachineGuid precisa estar
    /// disponivel, senao a impressao cai para o nome da maquina, que e fraco.
    /// </summary>
    [Fact]
    public void Encontra_ao_menos_uma_fonte_confiavel()
    {
        Assert.True(MachineFingerprint.SourceCount() >= 1,
            "Nenhuma fonte confiavel de identificacao foi encontrada nesta maquina.");
    }

    /// <summary>
    /// A impressao nao pode depender de estado guardado em memoria: ela e lida a cada
    /// abertura do app, em processo novo, e precisa sair igual.
    /// </summary>
    [Fact]
    public void Nao_depende_de_estado_guardado()
    {
        var primeira = MachineFingerprint.Current();

        GC.Collect();
        GC.WaitForPendingFinalizers();

        Assert.Equal(primeira, MachineFingerprint.Current());
    }
}
