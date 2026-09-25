using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using NvAPIWrapper.DRS;

namespace PhantonBoost.Gpu;

/// <summary>
/// Cria e ajusta perfis de jogo no driver da NVIDIA, usando a API oficial (DRS) - a mesma
/// que o Painel de Controle da NVIDIA usa. Nada aqui toca no processo do jogo.
/// </summary>
public static class NvidiaProfileAction
{
    private const string ProfileEntryType = "NvProfile";
    private const string SettingEntryType = "NvSetting";

    public static bool IsAvailable()
    {
        try
        {
            using var session = DriverSettingsSession.CreateAndLoad();
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Driver NVIDIA indisponivel para perfis: {ex.Message}");
            return false;
        }
    }

    public static TweakState Detect(GameProfileSpec spec)
    {
        try
        {
            using var session = DriverSettingsSession.CreateAndLoad();

            var profiles = ResolveProfiles(session, spec);
            if (profiles.Count == 0)
            {
                return TweakState.NotApplied;
            }

            var expected = profiles.Count * spec.Settings.Count;
            var applied = profiles.Sum(p => spec.Settings.Count(s => ReadSetting(p, s.Id) == s.Value));

            return applied == expected ? TweakState.Applied
                : applied == 0 ? TweakState.NotApplied
                : TweakState.Partial;
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Nao foi possivel ler o perfil de {spec.GameName}: {ex.Message}");
            return TweakState.Unknown;
        }
    }

    /// <summary>
    /// Aplica as configuracoes do perfil e devolve o estado anterior.
    /// </summary>
    public static IReadOnlyList<RestoreEntry> Apply(GameProfileSpec spec)
    {
        using var session = DriverSettingsSession.CreateAndLoad();

        var entries = new List<RestoreEntry>();
        var profiles = ResolveProfiles(session, spec);

        if (profiles.Count == 0)
        {
            // Nenhum perfil cobre esses executaveis ainda: criamos um nosso e registramos
            // que ele nao existia, para que desfazer signifique apaga-lo por inteiro.
            var created = DriverSettingsProfile.CreateProfile(session, spec.ProfileName, null);

            foreach (var executable in spec.Executables)
            {
                ProfileApplication.CreateApplication(
                    created, executable, spec.GameName, string.Empty, [], false, string.Empty);
            }

            entries.Add(new RestoreEntry(
                Kind: RestoreKind.NvidiaProfileSetting,
                Target: spec.ProfileName,
                PreviousValue: null,
                ValueType: ProfileEntryType));

            profiles = [created];
        }

        foreach (var profile in profiles)
        {
            foreach (var setting in spec.Settings)
            {
                var previous = ReadSetting(profile, setting.Id);

                entries.Add(new RestoreEntry(
                    Kind: RestoreKind.NvidiaProfileSetting,
                    Target: $"{profile.Name}|{(uint)setting.Id}",
                    PreviousValue: previous?.ToString(),
                    ValueType: SettingEntryType));

                try
                {
                    profile.SetSetting(setting.Id, setting.Value);
                }
                catch (Exception ex)
                {
                    throw new TweakApplyException(
                        $"Configuracao {setting.Id} do perfil {profile.Name}: {ex.Message}", entries, ex);
                }
            }
        }

        session.Save();
        AppLog.Info($"Perfil NVIDIA de {spec.GameName} aplicado em: {string.Join(", ", profiles.Select(p => p.Name))}.");

        return entries;
    }

    /// <summary>
    /// Desfaz uma entrada de perfil NVIDIA. Registrado no restaurador generico pelo modulo
    /// de GPU, para que o Core continue sem depender do driver da NVIDIA.
    /// </summary>
    public static void Restore(RestoreEntry entry)
    {
        using var session = DriverSettingsSession.CreateAndLoad();

        if (entry.ValueType == ProfileEntryType)
        {
            // O perfil inteiro foi criado pelo painel: desfazer e remove-lo.
            FindProfile(session, entry.Target)?.Delete();
            session.Save();
            return;
        }

        var separator = entry.Target.LastIndexOf('|');
        if (separator < 0 || !uint.TryParse(entry.Target[(separator + 1)..], out var settingId))
        {
            AppLog.Warn($"Entrada de perfil NVIDIA ilegivel, ignorada: {entry.Target}");
            return;
        }

        var profile = FindProfile(session, entry.Target[..separator]);
        if (profile is null)
        {
            return;
        }

        if (entry.DidNotExist)
        {
            // A configuracao nao estava definida: devolver ao padrao do driver, nao a zero.
            profile.DeleteSetting(settingId);
        }
        else if (uint.TryParse(entry.PreviousValue, out var previous))
        {
            profile.SetSetting(settingId, previous);
        }

        session.Save();
    }

    /// <summary>
    /// Encontra todos os perfis que ja cobrem os executaveis do jogo. A NVIDIA distribui
    /// perfis prontos para os jogos populares, e um executavel so pode pertencer a um perfil,
    /// entao ajustar o que existe e o caminho certo, nao criar um concorrente.
    /// <para>
    /// Sao varios de proposito: GTA V Enhanced e GTA V Legacy tem perfis separados no driver.
    /// Configurar so o primeiro deixaria de fora quem joga a outra versao.
    /// </para>
    /// </summary>
    private static List<DriverSettingsProfile> ResolveProfiles(DriverSettingsSession session, GameProfileSpec spec)
    {
        var found = new List<DriverSettingsProfile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var executable in spec.Executables)
        {
            try
            {
                if (session.FindApplicationProfile(executable) is { } profile && seen.Add(profile.Name))
                {
                    found.Add(profile);
                }
            }
            catch (Exception ex)
            {
                AppLog.Debug($"Sem perfil para {executable}: {ex.Message}");
            }
        }

        if (found.Count == 0 && FindProfile(session, spec.ProfileName) is { } ours)
        {
            found.Add(ours);
        }

        return found;
    }

    private static DriverSettingsProfile? FindProfile(DriverSettingsSession session, string name)
    {
        try
        {
            return session.FindProfileByName(name);
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Perfil '{name}' nao encontrado: {ex.Message}");
            return null;
        }
    }

    private static uint? ReadSetting(DriverSettingsProfile profile, KnownSettingId id)
    {
        try
        {
            return profile.GetSetting(id)?.CurrentValue as uint?;
        }
        catch
        {
            return null;
        }
    }
}
