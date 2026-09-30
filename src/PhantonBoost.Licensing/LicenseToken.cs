using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PhantonBoost.Licensing;

/// <summary>O que o servidor afirmou sobre esta licenca ao assinar o token.</summary>
public sealed record LicenseClaims
{
    /// <summary>Identificador da licenca.</summary>
    [JsonPropertyName("sub")]
    public required string Subject { get; init; }

    [JsonPropertyName("plan")]
    public required string Plan { get; init; }

    /// <summary>Impressao digital da maquina para a qual o token foi emitido.</summary>
    [JsonPropertyName("fp")]
    public required string Fingerprint { get; init; }

    [JsonPropertyName("iat")]
    public long IssuedAt { get; init; }

    [JsonPropertyName("exp")]
    public long ExpiresAt { get; init; }

    public DateTimeOffset ExpiresOn => DateTimeOffset.FromUnixTimeSeconds(ExpiresAt);
}

public enum LicenseRejection
{
    None,
    /// <summary>Nao parece um token.</summary>
    Malformed,
    /// <summary>Assinatura invalida: token forjado, adulterado, ou de outro servidor.</summary>
    Signature,
    Expired,
    /// <summary>Emitido para outra maquina.</summary>
    OtherMachine
}

public sealed record LicenseCheck(bool Valid, LicenseClaims? Claims, LicenseRejection Rejection)
{
    public static LicenseCheck Ok(LicenseClaims claims) => new(true, claims, LicenseRejection.None);

    public static LicenseCheck No(LicenseRejection motivo) => new(false, null, motivo);
}

/// <summary>
/// Confere o token de licenca que o servidor assinou.
/// <para>
/// Roda offline: enquanto o token valer, o app abre sem internet. E o que impede uma
/// oscilacao de conexao de derrubar quem pagou no meio de uma partida.
/// </para>
/// <para>
/// ES256 (ECDSA P-256 + SHA-256), nativo no .NET e no Node. O plano original dizia
/// Ed25519, mas o .NET 10 nao o traz de fabrica - foi conferido - e adicionar libsodium
/// ou BouncyCastle colocaria mais uma DLL nativa no instalador, aumentando o risco de
/// falso-positivo de antivirus, que e o maior inimigo de conversao deste produto.
/// </para>
/// </summary>
public static class LicenseToken
{
    /// <summary>
    /// Tolerancia para relogio adiantado ou atrasado na maquina do usuario. Relogio
    /// errado e comum, e recusar licenca boa por causa de dois minutos de diferenca
    /// geraria chamado de suporte sem causa real.
    /// </summary>
    private static readonly TimeSpan Folga = TimeSpan.FromMinutes(5);

    /// <param name="publicKeysSpkiBase64">
    /// Uma ou mais chaves publicas. Mais de uma existe para permitir rotacao: durante a
    /// troca o app aceita a antiga e a nova, e so depois a antiga sai.
    /// </param>
    public static LicenseCheck Verify(
        string token,
        IReadOnlyList<string> publicKeysSpkiBase64,
        string? expectedFingerprint = null,
        DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return LicenseCheck.No(LicenseRejection.Malformed);
        }

        var partes = token.Split('.');

        if (partes.Length != 3)
        {
            return LicenseCheck.No(LicenseRejection.Malformed);
        }

        byte[] assinatura;
        LicenseClaims? claims;

        try
        {
            assinatura = FromBase64Url(partes[2]);
            claims = JsonSerializer.Deserialize<LicenseClaims>(FromBase64Url(partes[1]));
        }
        catch (Exception)
        {
            return LicenseCheck.No(LicenseRejection.Malformed);
        }

        if (claims is null)
        {
            return LicenseCheck.No(LicenseRejection.Malformed);
        }

        var material = Encoding.ASCII.GetBytes(partes[0] + "." + partes[1]);

        // A assinatura e conferida antes de qualquer outra coisa: sem ela o conteudo do
        // token e so texto que o usuario escreveu, e ler prazo ou plano dali seria
        // acreditar em quem se quer verificar.
        if (!publicKeysSpkiBase64.Any(chave => Confere(chave, material, assinatura)))
        {
            return LicenseCheck.No(LicenseRejection.Signature);
        }

        var agora = now ?? DateTimeOffset.UtcNow;

        if (claims.ExpiresOn + Folga <= agora)
        {
            return LicenseCheck.No(LicenseRejection.Expired);
        }

        if (expectedFingerprint is not null
            && !string.Equals(claims.Fingerprint, expectedFingerprint, StringComparison.Ordinal))
        {
            return LicenseCheck.No(LicenseRejection.OtherMachine);
        }

        return LicenseCheck.Ok(claims);
    }

    private static bool Confere(string spkiBase64, byte[] material, byte[] assinatura)
    {
        try
        {
            using var chave = ECDsa.Create();
            chave.ImportSubjectPublicKeyInfo(Convert.FromBase64String(spkiBase64), out _);

            // O formato vai explicito por escolha, nao por necessidade: medido nesta
            // versao, o padrao do VerifyData ja e este mesmo par r||s cru que o
            // WebCrypto emite, e quem falharia seria Rfc3279DerSequence. Dizer o
            // formato deixa o contrato de rede escrito no codigo e protege caso um dia
            // esse padrao mude - se mudasse em silencio, toda licenca legitima passaria
            // a ser recusada sem excecao nenhuma, so um "false".
            return chave.VerifyData(
                material, assinatura, HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception)
        {
            // Chave publica malformada nao pode derrubar o app: conta como nao confere.
            return false;
        }
    }

    private static byte[] FromBase64Url(string valor)
    {
        var padrao = valor.Replace('-', '+').Replace('_', '/');
        var resto = padrao.Length % 4;

        return Convert.FromBase64String(resto == 0 ? padrao : padrao.PadRight(padrao.Length + 4 - resto, '='));
    }
}
