using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Tweaks;
using Microsoft.Win32;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// Testes do motor completo: uma sessao aplicada precisa ser desfeita por inteiro, e o
/// snapshot precisa sobreviver a ida e volta do disco - e nele que mora a promessa de
/// reversibilidade que o produto vende.
/// </summary>
public sealed class TweakEngineTests : IDisposable
{
    private const string TestKey = @"Software\PhantonBoost\__tests_engine__";

    private readonly string _storeDir = Path.Combine(
        Path.GetTempPath(), "fpsboost-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        using (var software = Registry.CurrentUser.OpenSubKey(@"Software\PhantonBoost", writable: true))
        {
            software?.DeleteSubKeyTree("__tests_engine__", throwOnMissingSubKey: false);
        }

        if (Directory.Exists(_storeDir))
        {
            Directory.Delete(_storeDir, recursive: true);
        }
    }

    [Fact]
    public async Task Sessao_aplicada_e_revertida_nao_deixa_rastro()
    {
        Write("JaExistia", 5);

        var engine = new TweakEngine([new FakeTweak()], new SnapshotStore(_storeDir));

        var report = await engine.ApplyAsync([new FakeTweak()], "Teste", createRestorePoint: false);

        Assert.False(report.HasFailures);
        Assert.Equal(1, report.AppliedCount);
        Assert.Equal(42, Read("JaExistia"));
        Assert.Equal(1, Read("Novo"));

        var failures = await engine.RevertAsync(report.Session);

        Assert.Empty(failures);
        Assert.Equal(5, Read("JaExistia"));
        Assert.Null(Read("Novo"));
    }

    [Fact]
    public async Task Reaplicar_nao_sobrescreve_o_estado_original_guardado()
    {
        Write("JaExistia", 5);

        var engine = new TweakEngine([new FakeTweak()], new SnapshotStore(_storeDir));

        // Duas aplicacoes seguidas: a segunda encontra tudo aplicado e nao pode gravar
        // um snapshot dizendo que o valor original era 42.
        await engine.ApplyAsync([new FakeTweak()], "Teste", createRestorePoint: false);
        var segunda = await engine.ApplyAsync([new FakeTweak()], "Teste", createRestorePoint: false);

        Assert.Equal(0, segunda.AppliedCount);
        Assert.All(segunda.Session.Snapshots, s => Assert.Empty(s.Entries));
    }

    [Fact]
    public void Snapshot_sobrevive_a_ida_e_volta_do_disco()
    {
        var store = new SnapshotStore(_storeDir);

        var session = new ApplySession
        {
            Id = ApplySession.NewId(),
            StartedAt = DateTimeOffset.Now,
            ProfileName = "Competitivo",
            RestorePointCreated = true,
            RequiresReboot = true,
            Snapshots =
            [
                TweakSnapshot.For("system.hags",
                    new RestoreEntry(RestoreKind.RegistryValue, @"HKLM\Teste|HwSchMode", "1", "DWord")),
                TweakSnapshot.For("services.sysmain",
                    new RestoreEntry(RestoreKind.Service, "SysMain", "2;True", "ServiceConfig"))
            ]
        };

        store.Save(session);

        var recarregada = store.LoadAll().Single(s => s.Id == session.Id);

        Assert.Equal("Competitivo", recarregada.ProfileName);
        Assert.True(recarregada.RequiresReboot);
        Assert.Equal(2, recarregada.Snapshots.Count);
        Assert.Equal(2, recarregada.ChangedValueCount);

        // O tipo da entrada precisa voltar como enum, nao como numero solto:
        // e por ele que o restaurador escolhe o caminho de reversao.
        var servico = recarregada.Snapshots.Single(s => s.TweakId == "services.sysmain").Entries[0];
        Assert.Equal(RestoreKind.Service, servico.Kind);
        Assert.Equal("2;True", servico.PreviousValue);
    }

    private static object? Read(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(TestKey);
        return key?.GetValue(name);
    }

    private static void Write(string name, int value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(TestKey, writable: true);
        key!.SetValue(name, value, RegistryValueKind.DWord);
    }

    /// <summary>Otimizacao de mentira que mexe so na chave de teste.</summary>
    private sealed class FakeTweak : RegistryTweak
    {
        public override string Id => "teste.fake";

        public override string Name => "Otimizacao de teste";

        public override string Description => "Existe apenas nos testes.";

        public override string ExpectedGain => "Nenhum";

        public override TweakCategory Category => TweakCategory.System;

        public override RiskLevel Risk => RiskLevel.Safe;

        protected override IReadOnlyList<RegistryValueSpec> Values =>
        [
            RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "JaExistia", 42),
            RegistryValueSpec.Dword(RegistryHive.CurrentUser, TestKey, "Novo", 1)
        ];
    }
}
