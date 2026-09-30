using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace PhantonBoost.Licensing;

/// <summary>
/// Identifica esta maquina para vincular a licenca a ela.
/// <para>
/// A escolha das fontes foi medida, nao herdada do senso comum. Numa maquina real de
/// desenvolvimento, os identificadores que todo mundo usa se mostraram imprestaveis:
/// </para>
/// <list type="bullet">
/// <item><description>
/// <c>Win32_ComputerSystemProduct.UUID</c> devolveu
/// <c>03000200-0400-0500-0006-000700080009</c> - a sequencia 0,2,4,5,6,7,8,9 e um
/// valor de fabrica que varias placas-mae repetem. Vincular licenca a isso faria
/// milhares de maquinas compartilharem a mesma impressao digital.
/// </description></item>
/// <item><description>
/// <c>Win32_Processor.ProcessorId</c> sai do CPUID: e igual em toda CPU do mesmo
/// modelo. Nao identifica maquina nenhuma.
/// </description></item>
/// <item><description>
/// Numero de serie da placa-mae e da BIOS vieram literalmente como <c>None</c>.
/// </description></item>
/// </list>
/// <para>
/// O que sobrou e o que funciona: o <c>MachineGuid</c>, sorteado pelo Windows na
/// instalacao, somado ao numero de serie do volume de sistema. Trocar de HD ou
/// reinstalar o Windows gera outra impressao - o cliente solta a maquina antiga na area
/// dele e reativa, que e o mesmo fluxo de trocar de PC.
/// </para>
/// </summary>
public static class MachineFingerprint
{
    private const string ChaveCriptografia = @"SOFTWARE\Microsoft\Cryptography";

    /// <summary>
    /// Valores que aparecem quando o fabricante nao preencheu o campo. Nenhum deles
    /// identifica maquina, e todos sao comuns o suficiente para causar colisao.
    /// </summary>
    private static readonly string[] Genericos =
    [
        "", "none", "default string", "to be filled by o.e.m.",
        "system serial number", "0", "00000000-0000-0000-0000-000000000000",
        "ffffffff-ffff-ffff-ffff-ffffffffffff"
    ];

    /// <summary>
    /// Impressao digital desta maquina: 32 caracteres hexadecimais.
    /// <para>
    /// E um hash; os identificadores originais nunca saem daqui nem sobem para o
    /// servidor. O servidor so precisa saber se e a mesma maquina de antes, e para isso
    /// o hash basta.
    /// </para>
    /// </summary>
    public static string Current()
    {
        var partes = new List<string>();

        if (Util(MachineGuid()) is { } guid)
        {
            partes.Add("mg:" + guid);
        }

        if (Util(VolumeDeSistema()) is { } volume)
        {
            partes.Add("vs:" + volume);
        }

        // Nenhuma fonte util e improvavel, mas se acontecer e melhor uma impressao
        // fraca e estavel do que o app recusar a ativacao de um cliente pagante.
        if (partes.Count == 0)
        {
            partes.Add("mn:" + Environment.MachineName.ToLowerInvariant());
        }

        var material = string.Join("|", partes);
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(material));

        // Metade do SHA-256 ja da margem de sobra contra colisao numa base de
        // assinantes, e deixa a impressao curta o bastante para caber em log e tela.
        return Convert.ToHexStringLower(digest.AsSpan(0, 16));
    }

    /// <summary>Quantas fontes de identificacao esta maquina ofereceu. Para diagnostico.</summary>
    public static int SourceCount() =>
        (Util(MachineGuid()) is null ? 0 : 1) + (Util(VolumeDeSistema()) is null ? 0 : 1);

    /// <summary>
    /// Descarta valor de fabrica. Um campo preenchido com "None" parece dado e nao e:
    /// aceitar isso faria toda maquina daquele fabricante virar a mesma.
    /// </summary>
    private static string? Util(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var limpo = valor.Trim();

        return Genericos.Contains(limpo.ToLowerInvariant()) ? null : limpo;
    }

    /// <summary>
    /// GUID que o Windows sorteia ao ser instalado. E o identificador mais confiavel
    /// disponivel sem privilegio especial: nao depende do fabricante ter preenchido
    /// campo nenhum.
    /// </summary>
    private static string? MachineGuid()
    {
        try
        {
            // Sempre na visao de 64 bits: um processo de 32 bits leria a chave
            // redirecionada e encontraria outro valor na mesma maquina.
            using var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var chave = raiz.OpenSubKey(ChaveCriptografia);

            return chave?.GetValue("MachineGuid") as string;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Numero de serie do volume onde o Windows esta instalado.</summary>
    private static string? VolumeDeSistema()
    {
        try
        {
            var raiz = Path.GetPathRoot(Environment.SystemDirectory);

            if (raiz is null)
            {
                return null;
            }

            var info = new DriveInfo(raiz);

            // O rotulo do volume e o nome que o usuario deu ao disco, e ele troca. O
            // que interessa e o numero de serie, que so muda em formatacao.
            return info.IsReady ? VolumeSerial(raiz) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? VolumeSerial(string raiz)
    {
        try
        {
            using var procura = new System.Management.ManagementObjectSearcher(
                $"SELECT VolumeSerialNumber FROM Win32_LogicalDisk WHERE DeviceID = '{raiz.TrimEnd('\\')}'");

            foreach (var disco in procura.Get().Cast<System.Management.ManagementObject>())
            {
                using (disco)
                {
                    return disco["VolumeSerialNumber"]?.ToString();
                }
            }
        }
        catch (Exception)
        {
            // WMI indisponivel nao pode impedir a ativacao: o MachineGuid sozinho serve.
        }

        return null;
    }
}
