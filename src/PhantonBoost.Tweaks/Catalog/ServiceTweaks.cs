using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Hardware;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Base das otimizacoes que desativam servicos do Windows. Guarda o modo de inicializacao
/// anterior e se o servico estava rodando, para que a reversao devolva o estado exato.
/// </summary>
public abstract class ServiceTweak : TweakBase
{
    protected abstract IReadOnlyList<string> ServiceNames { get; }

    public override TweakCategory Category => TweakCategory.System;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default) =>
        Task.FromResult(ServiceNames.Any(ServiceAction.Exists)
            ? CompatResult.Ok
            : CompatResult.No("Este servico nao existe nesta instalacao do Windows."));

    public override Task<TweakState> DetectAsync(CancellationToken ct = default)
    {
        var present = ServiceNames.Where(ServiceAction.Exists).ToList();

        if (present.Count == 0)
        {
            return Task.FromResult(TweakState.NotSupported);
        }

        var disabled = present.Count(s => ServiceAction.Detect(s, ServiceStart.Disabled) == TweakState.Applied);

        return Task.FromResult(
            disabled == present.Count ? TweakState.Applied
            : disabled == 0 ? TweakState.NotApplied
            : TweakState.Partial);
    }

    public override Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default)
    {
        var entries = new List<RestoreEntry>();

        foreach (var service in ServiceNames.Where(ServiceAction.Exists))
        {
            if (ServiceAction.Detect(service, ServiceStart.Disabled) == TweakState.Applied)
            {
                continue;
            }

            try
            {
                entries.Add(ServiceAction.Apply(service, ServiceStart.Disabled));
            }
            catch (Exception ex)
            {
                throw new TweakApplyException($"Servico {service}: {ex.Message}", entries, ex);
            }
        }

        return Task.FromResult(TweakSnapshot.For(Id, entries));
    }
}

/// <summary>SysMain (antigo Superfetch).</summary>
public sealed class SysMainTweak(SystemProfile profile) : ServiceTweak
{
    public override string Id => "services.sysmain";

    public override string Name => "SysMain (Superfetch) desativado";

    public override string Description =>
        "O SysMain adivinha o que voce vai abrir e carrega na RAM antes. Isso fazia sentido na "
        + "epoca do HD mecanico; em SSD ele so gasta CPU e disco sem retorno.";

    public override string ExpectedGain => "Menos uso de disco em segundo plano e RAM livre";

    public override TweakCategory Category => TweakCategory.Storage;

    protected override IReadOnlyList<string> ServiceNames => ["SysMain"];

    /// <summary>
    /// So oferecido em SSD. Em HD mecanico o SysMain realmente ajuda, e desativa-lo
    /// deixaria a maquina do usuario pior.
    /// </summary>
    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
    {
        var systemDisk = profile.Disks.FirstOrDefault(d =>
            d.DriveLetters.Any(l => l.Equals("C:", StringComparison.OrdinalIgnoreCase)));

        if (systemDisk is { Media: MediaKind.Hdd })
        {
            return Task.FromResult(CompatResult.No(
                "Seu Windows esta em HD mecanico, onde o SysMain ajuda de verdade. Manter ligado."));
        }

        return base.IsCompatibleAsync(ct);
    }
}

/// <summary>Telemetria de diagnostico.</summary>
public sealed class DiagTrackTweak : ServiceTweak
{
    public override string Id => "services.diagtrack";

    public override string Name => "Telemetria de diagnostico desativada";

    public override string Description =>
        "Servico que coleta e envia dados de uso para a Microsoft. Nao participa de nada que o "
        + "jogo precise.";

    public override string ExpectedGain => "Menos CPU, disco e rede em segundo plano";

    public override TweakCategory Category => TweakCategory.Privacy;

    protected override IReadOnlyList<string> ServiceNames => ["DiagTrack", "dmwappushservice"];
}

/// <summary>Servicos do Xbox.</summary>
public sealed class XboxServicesTweak : ServiceTweak
{
    public override string Id => "services.xbox";

    public override string Name => "Servicos do Xbox desativados";

    public override string Description =>
        "Conjunto de servicos usado por Game Pass, salvamento em nuvem do Xbox e Game Bar. "
        + "Quem joga so CS2, Fortnite e GTA pela Steam, Epic ou Rockstar nao usa nada disso.";

    public override string ExpectedGain => "Alguns processos a menos ocupando RAM";

    public override string ConsentWarning =>
        "Se voce usa Game Pass, joga algum titulo da Microsoft Store ou depende do salvamento em "
        + "nuvem do Xbox, NAO ative esta opcao: esses recursos param de funcionar ate voce "
        + "reverter aqui no painel.";

    protected override IReadOnlyList<string> ServiceNames =>
        ["XblAuthManager", "XblGameSave", "XboxNetApiSvc", "XboxGipSvc"];
}
