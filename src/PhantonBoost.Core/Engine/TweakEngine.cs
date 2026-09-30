using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Core.Engine;

/// <param name="Compat">Compatibilidade com esta maquina. Incompativel nunca e oferecido.</param>
public sealed record TweakStatus(ITweak Tweak, TweakState State, CompatResult Compat)
{
    public bool IsAvailable => Compat.IsCompatible;
}

public sealed record ApplyProgress(int Current, int Total, string TweakName);

public sealed record ApplyReport(
    ApplySession Session,
    IReadOnlyList<string> Failures,
    int AppliedCount)
{
    public bool HasFailures => Failures.Count > 0;
}

/// <summary>
/// Orquestra deteccao, aplicacao e reversao. Duas garantias definem o desenho:
/// o snapshot vai para o disco antes da primeira escrita no sistema, e uma otimizacao
/// que falha no meio e desfeita na hora, sem contaminar as demais.
/// </summary>
public sealed class TweakEngine(IReadOnlyList<ITweak> catalog, SnapshotStore store)
{
    public IReadOnlyList<ITweak> Catalog { get; } = catalog;

    public ITweak? Find(string id) =>
        Catalog.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Le o estado de todas as otimizacoes.
    /// <para>
    /// Roda dentro de Task.Run de proposito. Quase toda otimizacao devolve Task.FromResult,
    /// ou seja, o trabalho acontece antes de a Task existir e nao ha ponto de espera real:
    /// sem isso a deteccao inteira executaria na thread de quem chamou, que e a da
    /// interface, e a tela congelaria ate terminar.
    /// </para>
    /// </summary>
    public Task<IReadOnlyList<TweakStatus>> DetectAllAsync(CancellationToken ct = default) =>
        Task.Run(() => DetectAll(ct), ct);

    private async Task<IReadOnlyList<TweakStatus>> DetectAll(CancellationToken ct)
    {
        var statuses = new List<TweakStatus>(Catalog.Count);

        foreach (var tweak in Catalog)
        {
            ct.ThrowIfCancellationRequested();

            CompatResult compat;
            TweakState state;

            try
            {
                compat = await tweak.IsCompatibleAsync(ct);
                state = compat.IsCompatible ? await tweak.DetectAsync(ct) : TweakState.NotSupported;
            }
            catch (Exception ex)
            {
                AppLog.Error($"Falha ao detectar {tweak.Id}.", ex);
                compat = CompatResult.Ok;
                state = TweakState.Unknown;
            }

            statuses.Add(new TweakStatus(tweak, state, compat));
        }

        return statuses;
    }

    /// <summary>
    /// Aplica um conjunto de otimizacoes como uma unica sessao reversivel.
    /// </summary>
    /// <param name="createRestorePoint">
    /// Deve vir ligado sempre que houver otimizacao de risco <see cref="RiskLevel.Advanced"/>.
    /// </param>
    public async Task<ApplyReport> ApplyAsync(
        IReadOnlyList<ITweak> tweaks,
        string profileName,
        bool createRestorePoint,
        IProgress<ApplyProgress>? progress = null,
        CancellationToken ct = default)
    {
        var restorePoint = createRestorePoint
            ? SystemRestorePoint.Create($"PhantonBoost - antes do perfil {profileName}")
            : new RestorePointResult(false, "Ponto de restauracao nao solicitado para este perfil.");

        var session = new ApplySession
        {
            Id = ApplySession.NewId(),
            StartedAt = DateTimeOffset.Now,
            ProfileName = profileName,
            Snapshots = [],
            RestorePointCreated = restorePoint.Created,
            RestorePointNote = restorePoint.Note
        };

        // A sessao nasce no disco vazia: se a energia cair na primeira escrita,
        // o arquivo ja existe e recebe os snapshots que vierem.
        store.Save(session);

        var snapshots = new List<TweakSnapshot>();
        var failures = new List<string>();
        var applied = 0;
        var requiresReboot = false;

        for (var i = 0; i < tweaks.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            var tweak = tweaks[i];
            progress?.Report(new ApplyProgress(i + 1, tweaks.Count, tweak.Name));

            try
            {
                var snapshot = await tweak.ApplyAsync(ct);
                snapshots.Add(snapshot);

                if (snapshot.Entries.Count > 0)
                {
                    applied++;
                    requiresReboot |= tweak.RequiresReboot;
                }

                session = session with { Snapshots = snapshots.ToList(), RequiresReboot = requiresReboot };
                store.Save(session);

                AppLog.Info($"Aplicado {tweak.Id}: {snapshot.Entries.Count} valor(es) alterado(s).");
            }
            catch (TweakApplyException ex)
            {
                // Falha no meio da otimizacao: desfaz o que ela ja tinha mexido, para que
                // nenhuma otimizacao fique aplicada pela metade.
                AppLog.Error($"{tweak.Id} falhou no meio; revertendo o que ja foi alterado.", ex);
                SnapshotRestorer.Restore(TweakSnapshot.For(tweak.Id, ex.PartialEntries));
                failures.Add($"{tweak.Name}: {ex.Message}");
            }
            catch (Exception ex)
            {
                AppLog.Error($"{tweak.Id} falhou.", ex);
                failures.Add($"{tweak.Name}: {ex.Message}");
            }
        }

        session = session with { Snapshots = snapshots, RequiresReboot = requiresReboot };
        store.Save(session);

        return new ApplyReport(session, failures, applied);
    }

    /// <summary>
    /// Desfaz uma sessao inteira, na ordem inversa a da aplicacao.
    /// </summary>
    public Task<IReadOnlyList<string>> RevertAsync(ApplySession session, CancellationToken ct = default) =>
        Task.Run(IReadOnlyList<string> () =>
        {
            var failures = new List<string>();

            foreach (var snapshot in session.Snapshots.Reverse())
            {
                ct.ThrowIfCancellationRequested();
                failures.AddRange(SnapshotRestorer.Restore(snapshot));
            }

            store.MarkReverted(session);
            AppLog.Info($"Sessao {session.Id} revertida ({failures.Count} falha(s)).");

            return failures;
        }, ct);

    /// <summary>
    /// Desfaz tudo que o painel ja alterou nesta maquina, da aplicacao mais recente para a
    /// mais antiga. E o botao de panico: precisa funcionar mesmo com o catalogo mudado.
    /// </summary>
    public async Task<IReadOnlyList<string>> RevertAllAsync(CancellationToken ct = default)
    {
        var failures = new List<string>();

        foreach (var session in store.LoadAll().Where(s => !s.IsReverted))
        {
            failures.AddRange(await RevertAsync(session, ct));
        }

        return failures;
    }
}
