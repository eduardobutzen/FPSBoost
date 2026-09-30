using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// Quanto tempo o Windows espera a placa de video responder antes de reiniciar o driver.
/// O padrao de dois segundos e curto para carga pesada, e o reinicio aparece como uma
/// tela preta no meio do jogo.
/// </summary>
public sealed class TdrDelayTweak : RegistryTweak
{
    public override string Id => "gpu.tdr-delay";

    public override string Name => "Mais paciencia antes de reiniciar o driver de video";

    public override string Description =>
        "Aumenta de 2 para 10 segundos o tempo que o Windows espera a placa responder "
        + "antes de reiniciar o driver, o que evita a tela preta em carga pesada.";

    public override string ExpectedGain => "Menos reinicio de driver em cena pesada";

    public override TweakCategory Category => TweakCategory.Gpu;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override bool RequiresReboot => true;

    public override string? ConsentWarning =>
        "Se a placa realmente travar, a maquina vai ficar sem imagem por dez segundos em "
        + "vez de dois antes de se recuperar.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "TdrDelay", 10)
    ];
}

/// <summary>
/// Servicos e tarefas que a NVIDIA instala so para coletar uso. Nada do driver de video
/// depende deles.
/// </summary>
public sealed class NvidiaTelemetryTweak : ServiceTweak
{
    public override string Id => "gpu.nvidia-telemetry";

    public override string Name => "Telemetria da NVIDIA desligada";

    public override string Description =>
        "Desativa os servicos que a NVIDIA instala para coletar dados de uso. O driver e "
        + "o Painel de Controle continuam funcionando normalmente.";

    public override string ExpectedGain => "Um servico residente a menos";

    public override TweakCategory Category => TweakCategory.Gpu;

    public override RiskLevel Risk => RiskLevel.Safe;

    /// <summary>
    /// So o container de telemetria. O NvContainerLocalSystem parece ser da mesma
    /// familia pelo nome, mas e dele que o Painel de Controle da NVIDIA depende -
    /// desliga-lo quebraria justamente o que esta descricao promete preservar.
    /// </summary>
    protected override IReadOnlyList<string> ServiceNames => ["NvTelemetryContainer"];
}

/// <summary>
/// O spooler de impressao fica residente mesmo sem impressora instalada.
/// </summary>
public sealed class PrintSpoolerTweak : ServiceTweak
{
    public override string Id => "service.print-spooler";

    public override string Name => "Spooler de impressao desligado";

    public override string Description =>
        "Desativa o servico de impressao, que fica carregado mesmo em maquina sem "
        + "impressora.";

    public override string ExpectedGain => "Um servico residente a menos";

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override string? ConsentWarning =>
        "Voce nao conseguira imprimir nem gerar PDF pela impressora do Windows ate religar.";

    protected override IReadOnlyList<string> ServiceNames => ["Spooler"];
}

/// <summary>
/// Permite que outra maquina da rede leia e escreva no seu registro.
/// </summary>
public sealed class RemoteRegistryTweak : ServiceTweak
{
    public override string Id => "service.remote-registry";

    public override string Name => "Registro remoto desligado";

    public override string Description =>
        "Fecha o servico que permite a outra maquina da rede ler e alterar o registro "
        + "deste PC.";

    public override string ExpectedGain => "Sem ganho de FPS; fecha uma porta desnecessaria";

    public override TweakCategory Category => TweakCategory.Privacy;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<string> ServiceNames => ["RemoteRegistry"];
}

/// <summary>
/// A indexacao do Windows Search varre o disco em segundo plano. Em maquina com jogos
/// grandes, a varredura pega justamente as pastas maiores.
/// </summary>
public sealed class WindowsSearchTweak : ServiceTweak
{
    public override string Id => "service.windows-search";

    public override string Name => "Indexacao do Windows Search desligada";

    public override string Description =>
        "Para a varredura que o Windows faz em segundo plano para montar o indice de "
        + "busca, que percorre tambem as pastas dos jogos.";

    public override string ExpectedGain => "Menos leitura de disco em segundo plano";

    public override TweakCategory Category => TweakCategory.Storage;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override string? ConsentWarning =>
        "A busca do menu Iniciar por arquivos fica lenta, porque passa a varrer o disco "
        + "na hora em vez de consultar o indice. Buscar programas continua rapido.";

    protected override IReadOnlyList<string> ServiceNames => ["WSearch"];
}
