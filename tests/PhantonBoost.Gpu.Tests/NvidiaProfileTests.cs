using PhantonBoost.Core.Tweaks;
using PhantonBoost.Gpu;
using NvAPIWrapper.DRS;
using Xunit;

namespace PhantonBoost.Gpu.Tests;

/// <summary>
/// Testes do modulo NVIDIA contra o driver de verdade. Tudo acontece num perfil descartavel,
/// para um executavel que nao existe: nenhum perfil de jogo real e tocado, e o teste limpa
/// o que criou mesmo quando falha.
/// </summary>
public sealed class NvidiaProfileTests : IDisposable
{
    private const string FakeExecutable = "fpsboost-selftest.exe";
    private const string FakeProfile = "PhantonBoost - Autoteste";

    private static readonly GameProfileSpec Spec = new(
        GameName: "Autoteste",
        Tag: GameTag.None,
        ProfileName: FakeProfile,
        Executables: [FakeExecutable],
        Settings:
        [
            new NvidiaSetting(KnownSettingId.PreferredPerformanceState, 1, "energia maxima"),
            new NvidiaSetting(KnownSettingId.PreRenderLimit, 1, "uma imagem na fila"),
            new NvidiaSetting(KnownSettingId.PerformanceStateShaderDiskCache, 1, "cache de shader")
        ]);

    public NvidiaProfileTests()
    {
        // Sem NVIDIA o teste e pulado de verdade, e nao "passa" em silencio:
        // teste de hardware que passa sozinho numa maquina sem o hardware e armadilha.
        Skip.IfNot(NvidiaProfileAction.IsAvailable(), "Requer uma placa NVIDIA com driver instalado.");

        DeleteTestProfile();
    }

    public void Dispose() => DeleteTestProfile();

    [SkippableFact]
    public void Perfil_criado_pelo_painel_some_por_inteiro_ao_reverter()
    {
        Assert.Equal(TweakState.NotApplied, NvidiaProfileAction.Detect(Spec));

        var entries = NvidiaProfileAction.Apply(Spec);

        Assert.Equal(TweakState.Applied, NvidiaProfileAction.Detect(Spec));
        Assert.True(ProfileExists());

        // O snapshot precisa registrar que o perfil nao existia, senao a reversao deixaria
        // um perfil orfao criado pelo painel na maquina do usuario.
        Assert.Contains(entries, e => e.ValueType == "NvProfile" && e.DidNotExist);

        Revert(entries);

        Assert.False(ProfileExists());
        Assert.Equal(TweakState.NotApplied, NvidiaProfileAction.Detect(Spec));
    }

    [SkippableFact]
    public void Perfil_preexistente_mantem_se_e_recupera_o_valor_anterior()
    {
        // Simula o caso real: a NVIDIA ja distribui perfis prontos para CS2, Fortnite e GTA V,
        // com parte das configuracoes definidas. O painel ajusta esses perfis, nao cria outros.
        using (var session = DriverSettingsSession.CreateAndLoad())
        {
            var profile = DriverSettingsProfile.CreateProfile(session, FakeProfile, null);
            ProfileApplication.CreateApplication(
                profile, FakeExecutable, "Autoteste", string.Empty, [], false, string.Empty);

            profile.SetSetting(KnownSettingId.PreferredPerformanceState, 5u); // OptimalPower
            session.Save();
        }

        var entries = NvidiaProfileAction.Apply(Spec);

        Assert.Equal(TweakState.Applied, NvidiaProfileAction.Detect(Spec));
        Assert.Equal(1u, ReadSetting(KnownSettingId.PreferredPerformanceState));
        Assert.Contains(entries, e => e.PreviousValue == "5");

        // Nao criamos o perfil, entao nada no snapshot pode mandar apaga-lo.
        Assert.DoesNotContain(entries, e => e.ValueType == "NvProfile");

        Revert(entries);

        Assert.True(ProfileExists());
        Assert.Equal(5u, ReadSetting(KnownSettingId.PreferredPerformanceState));

        // O que nao estava definido volta a nao estar, em vez de virar zero.
        Assert.Null(ReadSetting(KnownSettingId.PerformanceStateShaderDiskCache));
    }

    private static void Revert(IEnumerable<RestoreEntry> entries)
    {
        foreach (var entry in entries.Reverse())
        {
            NvidiaProfileAction.Restore(entry);
        }
    }

    private static bool ProfileExists() => FindTestProfile() is not null;

    private static uint? ReadSetting(KnownSettingId id)
    {
        using var session = DriverSettingsSession.CreateAndLoad();

        try
        {
            return session.FindProfileByName(FakeProfile)?.GetSetting(id)?.CurrentValue as uint?;
        }
        catch
        {
            return null;
        }
    }

    private static DriverSettingsProfile? FindTestProfile()
    {
        using var session = DriverSettingsSession.CreateAndLoad();

        try
        {
            return session.FindProfileByName(FakeProfile);
        }
        catch
        {
            return null;
        }
    }

    private static void DeleteTestProfile()
    {
        using var session = DriverSettingsSession.CreateAndLoad();

        try
        {
            session.FindProfileByName(FakeProfile)?.Delete();
            session.Save();
        }
        catch
        {
            // Nao existia; nada a limpar.
        }
    }
}
