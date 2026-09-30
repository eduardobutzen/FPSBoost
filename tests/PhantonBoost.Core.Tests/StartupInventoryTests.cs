using PhantonBoost.Core.Startup;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// Inicializacao do Windows. Estes testes so leem o sistema e conferem o formato do valor
/// que sera escrito - nenhum deles liga ou desliga um item de verdade, porque isso mudaria
/// a maquina de quem esta rodando a suite.
/// </summary>
public sealed class StartupInventoryTests
{
    /// <summary>
    /// O formato foi conferido no registro de uma maquina real antes de virar codigo:
    /// doze bytes, o primeiro valendo 2 para ligado e 3 para desligado. Errar esse byte
    /// faz o Windows ignorar a mudanca em silencio - nao ha erro, so nao funciona.
    /// </summary>
    [Fact]
    public void O_selo_de_ligado_tem_doze_bytes_comecando_em_dois()
    {
        var valor = StartupInventory.ApprovalValue(enabled: true);

        Assert.Equal(12, valor.Length);
        Assert.Equal(2, valor[0]);
        Assert.All(valor.Skip(1), b => Assert.Equal(0, b));
    }

    [Fact]
    public void O_selo_de_desligado_comeca_em_tres_e_carrega_o_horario()
    {
        var valor = StartupInventory.ApprovalValue(enabled: false);

        Assert.Equal(12, valor.Length);
        Assert.Equal(3, valor[0]);

        // O Gerenciador de Tarefas mostra "desativado em <data>" a partir destes bytes.
        var horario = BitConverter.ToInt64(valor, 4);
        var quando = DateTime.FromFileTimeUtc(horario);

        Assert.InRange(quando, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));
    }

    [Fact]
    public void Ler_a_inicializacao_nao_lanca_e_devolve_itens_coerentes()
    {
        var itens = StartupInventory.Read();

        Assert.All(itens, item =>
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Name));
            Assert.False(string.IsNullOrWhiteSpace(item.SourceLabel));
        });
    }

    [Fact]
    public void Item_protegido_nunca_e_alterado()
    {
        var protegido = new StartupItem(
            "SecurityHealth",
            @"C:\Windows\System32\SecurityHealthSystray.exe",
            StartupSource.MachineRegistry,
            IsEnabled: true,
            Protected: true,
            Note: "Protecao do Windows.");

        // Retorna false antes de tocar no registro: nada e escrito neste teste.
        Assert.False(StartupInventory.SetEnabled(protegido, enabled: false));
    }

    /// <summary>
    /// A protecao tem de valer para o item que o Read devolve, e nao so para um objeto
    /// montado a mao: o nome vem do registro, e a comparacao ignora maiusculas.
    /// </summary>
    [SkippableFact]
    public void A_protecao_do_Windows_e_marcada_como_protegida()
    {
        var seguranca = StartupInventory.Read()
            .FirstOrDefault(i => i.Name.Equals("SecurityHealth", StringComparison.OrdinalIgnoreCase));

        Skip.If(seguranca is null, "Esta maquina nao tem a entrada SecurityHealth.");

        Assert.True(seguranca!.Protected);
        Assert.NotNull(seguranca.Note);
    }
}
