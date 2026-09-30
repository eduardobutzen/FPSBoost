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

    /// <summary>
    /// Por quanto tempo uma sessao de leitura pode ser reaproveitada.
    /// <para>
    /// Abrir uma sessao custa perto de trezentos milissegundos, porque carrega os mais de
    /// sete mil perfis que a NVIDIA distribui com o driver. A tela de otimizacoes le os
    /// tres jogos em sequencia, com milissegundos de diferenca: sem reaproveitar, a mesma
    /// carga acontece tres vezes seguidas. A janela e curta de proposito, para que uma
    /// mudanca feita no Painel de Controle da NVIDIA apareca na proxima abertura da aba.
    /// </para>
    /// </summary>
    private static readonly TimeSpan JanelaDeLeitura = TimeSpan.FromSeconds(5);

    private static readonly Lock Trava = new();

    private static DriverSettingsSession? _sessao;
    private static Timer? _expiracao;
    private static bool? _disponivel;

    /// <summary>
    /// Roda uma leitura sobre uma sessao do driver, reaproveitando a anterior se ela ainda
    /// estiver dentro da janela. Escrita nao passa por aqui: <see cref="Apply"/> e
    /// <see cref="Restore"/> abrem sessao propria e descartam esta antes.
    /// </summary>
    private static T Lendo<T>(Func<DriverSettingsSession, T> leitura)
    {
        lock (Trava)
        {
            if (_sessao is null)
            {
                _sessao = DriverSettingsSession.CreateAndLoad();
            }

            // Cada leitura empurra a expiracao para frente; quando a rodada acaba, o
            // temporizador fecha a sessao sozinho. Sem isso o handle ficaria aberto
            // indefinidamente, atrapalhando quem tambem quer escrever no driver.
            _expiracao ??= new Timer(_ => FecharSessao(), null, Timeout.Infinite, Timeout.Infinite);
            _expiracao.Change(JanelaDeLeitura, Timeout.InfiniteTimeSpan);

            return leitura(_sessao);
        }
    }

    /// <summary>Fecha a sessao de leitura. Chamada antes de qualquer escrita.</summary>
    private static void FecharSessao()
    {
        lock (Trava)
        {
            try
            {
                _sessao?.Dispose();
            }
            catch (Exception ex)
            {
                AppLog.Debug($"Falha ao fechar a sessao do driver: {ex.Message}");
            }

            _sessao = null;
        }
    }

    /// <summary>
    /// Se o driver aceita trabalhar com perfis. A resposta e guardada para sempre: driver
    /// de video nao aparece nem some no meio da execucao do programa.
    /// </summary>
    public static bool IsAvailable()
    {
        if (_disponivel is { } lembrado)
        {
            return lembrado;
        }

        try
        {
            _disponivel = Lendo(_ => true);
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Driver NVIDIA indisponivel para perfis: {ex.Message}");
            _disponivel = false;
        }

        return _disponivel.Value;
    }

    public static TweakState Detect(GameProfileSpec spec)
    {
        try
        {
            return Lendo(session => Ler(session, spec));
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Nao foi possivel ler o perfil de {spec.GameName}: {ex.Message}");
            return TweakState.Unknown;
        }
    }

    private static TweakState Ler(DriverSettingsSession session, GameProfileSpec spec)
    {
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

    /// <summary>
    /// Aplica as configuracoes do perfil e devolve o estado anterior.
    /// </summary>
    public static IReadOnlyList<RestoreEntry> Apply(GameProfileSpec spec)
    {
        // Escrever com uma sessao de leitura aberta deixaria a leitura seguinte
        // devolvendo o estado antigo, e duas sessoes vivas disputam o mesmo driver.
        FecharSessao();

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
        // Escrever com uma sessao de leitura aberta deixaria a leitura seguinte
        // devolvendo o estado antigo, e duas sessoes vivas disputam o mesmo driver.
        FecharSessao();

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
