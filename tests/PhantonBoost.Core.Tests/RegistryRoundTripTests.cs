using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Tweaks;
using Microsoft.Win32;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// Testes da garantia central do produto: aplicar e depois reverter tem que devolver o
/// registro ao estado exato anterior. Tudo roda numa chave descartavel sob HKCU, nunca
/// nas chaves reais do Windows.
/// </summary>
public sealed class RegistryRoundTripTests : IDisposable
{
    private const string TestKey = @"Software\PhantonBoost\__tests__";

    public void Dispose()
    {
        using var software = Registry.CurrentUser.OpenSubKey(@"Software\PhantonBoost", writable: true);
        software?.DeleteSubKeyTree("__tests__", throwOnMissingSubKey: false);
    }

    [Fact]
    public void Reverter_apaga_valor_que_nao_existia_antes()
    {
        var spec = RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "NovoValor", 2);

        var entries = RegistryAction.Apply([spec]);
        Assert.Equal(2, Read("NovoValor"));

        SnapshotRestorer.Restore(TweakSnapshot.For("teste", entries));

        // Criado pela otimizacao, entao reverter significa sumir, nao virar zero.
        Assert.Null(Read("NovoValor"));
    }

    [Fact]
    public void Reverter_devolve_o_valor_anterior_intacto()
    {
        Write("ValorExistente", 7, RegistryValueKind.DWord);

        var spec = RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "ValorExistente", 99);
        var entries = RegistryAction.Apply([spec]);
        Assert.Equal(99, Read("ValorExistente"));

        SnapshotRestorer.Restore(TweakSnapshot.For("teste", entries));

        Assert.Equal(7, Read("ValorExistente"));
    }

    [Fact]
    public void Reverter_preserva_o_tipo_original_do_valor()
    {
        // O valor existia como texto; a otimizacao quer DWord. A volta tem que ser texto.
        Write("TipoTrocado", "manual", RegistryValueKind.String);

        var spec = RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "TipoTrocado", 1);
        var entries = RegistryAction.Apply([spec]);

        SnapshotRestorer.Restore(TweakSnapshot.For("teste", entries));

        using var key = Registry.CurrentUser.OpenSubKey(TestKey);
        Assert.Equal(RegistryValueKind.String, key!.GetValueKind("TipoTrocado"));
        Assert.Equal("manual", key.GetValue("TipoTrocado"));
    }

    [Fact]
    public void Reverter_recupera_dword_sem_sinal()
    {
        // NetworkThrottlingIndex volta a 0xFFFFFFFF, que estoura int com sinal.
        const int semSinal = unchecked((int)0xFFFFFFFF);
        Write("DwordGrande", semSinal, RegistryValueKind.DWord);

        var spec = RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "DwordGrande", 0);
        var entries = RegistryAction.Apply([spec]);
        Assert.Equal(0, Read("DwordGrande"));

        SnapshotRestorer.Restore(TweakSnapshot.For("teste", entries));

        Assert.Equal(semSinal, Read("DwordGrande"));
    }

    [Fact]
    public void Detectar_distingue_aplicado_de_parcial_e_nao_aplicado()
    {
        RegistryValueSpec[] specs =
        [
            RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "A", 1),
            RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "B", 1)
        ];

        Assert.Equal(TweakState.NotApplied, RegistryAction.Detect(specs));

        Write("A", 1, RegistryValueKind.DWord);
        Assert.Equal(TweakState.Partial, RegistryAction.Detect(specs));

        Write("B", 1, RegistryValueKind.DWord);
        Assert.Equal(TweakState.Applied, RegistryAction.Detect(specs));
    }

    [Fact]
    public void Aplicacao_que_falha_no_meio_devolve_o_que_ja_alterou()
    {
        RegistryValueSpec[] specs =
        [
            RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "Primeiro", 1),

            // Caminho invalido: a escrita falha e a excecao precisa trazer o que ja foi feito.
            RegistryValueSpec.Dword(RegistryHive.LocalMachine,
                @"SYSTEM\CurrentControlSet\Control\__chave_inexistente_sem_permissao__\x", "Segundo", 1)
        ];

        var erro = Assert.ThrowsAny<Exception>(() => RegistryAction.Apply(specs));
        var apply = Assert.IsType<TweakApplyException>(erro);

        Assert.NotEmpty(apply.PartialEntries);
        Assert.Equal(1, Read("Primeiro"));

        SnapshotRestorer.Restore(TweakSnapshot.For("teste", apply.PartialEntries));
        Assert.Null(Read("Primeiro"));
    }

    private static object? Read(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(TestKey);
        return key?.GetValue(name);
    }

    private static void Write(string name, object value, RegistryValueKind kind)
    {
        using var key = Registry.CurrentUser.CreateSubKey(TestKey, writable: true);
        key!.SetValue(name, value, kind);
    }
}
