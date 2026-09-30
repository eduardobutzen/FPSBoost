using Microsoft.Win32;
using PhantonBoost.Core.Actions;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.Tweaks.Catalog;

/// <summary>
/// O algoritmo de Nagle junta pacotes pequenos antes de enviar, para economizar banda.
/// Em jogo competitivo, onde cada pacote e um input, isso vira atraso puro.
/// <para>
/// Os valores sao por placa de rede, nao globais: por isso a lista e montada varrendo as
/// interfaces existentes a cada leitura, em vez de ser fixa como nas outras otimizacoes.
/// </para>
/// </summary>
public sealed class NagleTweak : RegistryTweak
{
    private const string Interfaces = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";

    public override string Id => "network.nagle";

    public override string Name => "Algoritmo de Nagle desligado";

    public override string Description =>
        "Faz a placa de rede enviar cada pacote na hora em vez de junta-los, tirando um "
        + "atraso que so existe para economizar banda.";

    public override string ExpectedGain => "Alguns ms a menos de latencia em jogo online";

    public override TweakCategory Category => TweakCategory.Network;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default) =>
        Task.FromResult(Placas().Count > 0
            ? CompatResult.Ok
            : CompatResult.No("Nenhuma interface de rede com IP configurado foi encontrada."));

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        .. Placas().SelectMany(caminho => new[]
        {
            RegistryValueSpec.Dword(RegistryHive.LocalMachine, caminho, "TcpAckFrequency", 1),
            RegistryValueSpec.Dword(RegistryHive.LocalMachine, caminho, "TCPNoDelay", 1)
        })
    ];

    /// <summary>
    /// So as interfaces que tem endereco configurado. As outras sao adaptadores virtuais
    /// e tuneis que nunca carregam trafego de jogo, e escrever neles seria sujeira.
    /// </summary>
    private static IReadOnlyList<string> Placas()
    {
        try
        {
            using var raiz = Registry.LocalMachine.OpenSubKey(Interfaces);

            if (raiz is null)
            {
                return [];
            }

            return
            [
                .. raiz.GetSubKeyNames()
                    .Where(nome =>
                    {
                        using var placa = raiz.OpenSubKey(nome);

                        return placa?.GetValue("DhcpIPAddress") is string { Length: > 0 }
                               || placa?.GetValue("IPAddress") is string[] { Length: > 0 };
                    })
                    .Select(nome => $@"{Interfaces}\{nome}")
            ];
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Nao foi possivel listar as interfaces de rede: {ex.Message}");
            return [];
        }
    }
}

/// <summary>
/// A Otimizacao de Entrega usa a sua banda para servir atualizacoes do Windows a outras
/// maquinas da internet. Em partida online isso compete com o jogo.
/// </summary>
public sealed class DeliveryOptimizationTweak : RegistryTweak
{
    public override string Id => "network.delivery-optimization";

    public override string Name => "Compartilhamento de atualizacoes desligado";

    public override string Description =>
        "Impede o Windows de usar a sua conexao para distribuir atualizacoes a outros PCs "
        + "na internet. As atualizacoes continuam chegando normalmente.";

    public override string ExpectedGain => "Banda de upload livre durante a partida";

    public override TweakCategory Category => TweakCategory.Network;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0)
    ];
}

/// <summary>
/// O Windows reserva por padrao 20% da banda para trafego com prioridade (QoS). Quase
/// nenhum programa domestico usa essa reserva, e ela fica ociosa.
/// </summary>
public sealed class QosReservationTweak : RegistryTweak
{
    public override string Id => "network.qos-reservation";

    public override string Name => "Reserva de banda do QoS liberada";

    public override string Description =>
        "Libera a fatia de banda que o Windows guarda para trafego prioritario e que "
        + "praticamente nenhum programa domestico chega a usar.";

    public override string ExpectedGain => "Banda cheia disponivel para o jogo";

    public override TweakCategory Category => TweakCategory.Network;

    public override RiskLevel Risk => RiskLevel.Safe;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", 0)
    ];
}

/// <summary>
/// O NTFS grava a data do ultimo acesso em cada arquivo lido. Num jogo que abre milhares
/// de arquivos ao carregar, isso vira escrita de disco que ninguem pediu.
/// </summary>
public sealed class NtfsLastAccessTweak : RegistryTweak
{
    public override string Id => "storage.ntfs-last-access";

    public override string Name => "Registro de ultimo acesso do NTFS desligado";

    public override string Description =>
        "Para de gravar a data de ultimo acesso a cada arquivo lido, o que gera escrita "
        + "em disco durante o carregamento de qualquer jogo.";

    public override string ExpectedGain => "Carregamento levemente mais rapido, menos escrita";

    public override TweakCategory Category => TweakCategory.Storage;

    public override RiskLevel Risk => RiskLevel.Safe;

    public override bool RequiresReboot => true;

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        // 0x80000001: desligado e definido pelo usuario, nao pelo padrao do sistema.
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\FileSystem",
            "NtfsDisableLastAccessUpdate", unchecked((int)0x80000001))
    ];
}

/// <summary>
/// Compatibilidade com nomes de arquivo no formato 8.3, do MS-DOS. Cada arquivo criado
/// em pasta com muitos itens paga por essa tabela.
/// </summary>
public sealed class Ntfs8Dot3Tweak : RegistryTweak
{
    public override string Id => "storage.ntfs-8dot3";

    public override string Name => "Nomes curtos do MS-DOS desligados";

    public override string Description =>
        "Para de manter a tabela de nomes no formato antigo de oito caracteres, que o "
        + "NTFS ainda cria por compatibilidade.";

    public override string ExpectedGain => "Criacao de arquivo mais rapida em pastas grandes";

    public override TweakCategory Category => TweakCategory.Storage;

    public override RiskLevel Risk => RiskLevel.Advanced;

    public override bool RequiresReboot => true;

    public override string? ConsentWarning =>
        "Programas muito antigos, de 16 bits, podem deixar de encontrar seus arquivos. "
        + "Os nomes curtos ja existentes continuam valendo.";

    protected override IReadOnlyList<RegistryValueSpec> Values =>
    [
        RegistryValueSpec.Dword(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisable8dot3NameCreation", 1)
    ];
}
