using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PhantonBoost.Licensing.Tests;

/// <summary>
/// Cria tokens assinados aqui mesmo, para os testes de fluxo.
/// <para>
/// Os vetores compartilhados com o servidor existem para provar <b>formato</b>: que o
/// que o Node assina o C# confere. Mas eles estao presos a uma maquina ficticia e a um
/// instante fixo, e por isso nao servem para testar o <b>fluxo</b> do app, que compara
/// com a maquina real e com a hora real - um token do arquivo de vetores vence sozinho
/// com o passar dos dias e o teste quebraria sem ninguem ter mexido em nada.
/// </para>
/// </summary>
internal static class TokenDeTeste
{
    /// <summary>Par novo a cada chamada, para um teste nao interferir no outro.</summary>
    internal static (string Publica, Func<string, DateTimeOffset, string> Assinar) NovoPar()
    {
        var chave = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publica = Convert.ToBase64String(chave.ExportSubjectPublicKeyInfo());

        string Assinar(string impressaoDigital, DateTimeOffset expiraEm)
        {
            var cabecalho = Base64Url("""{"alg":"ES256","typ":"JWT"}"""u8.ToArray());

            var corpo = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
            {
                ["sub"] = "lic_fluxo",
                ["plan"] = "anual",
                ["fp"] = impressaoDigital,
                ["iat"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                ["exp"] = expiraEm.ToUnixTimeSeconds(),
            }));

            var material = Encoding.ASCII.GetBytes(cabecalho + "." + corpo);

            // Mesmo formato que o WebCrypto do servidor emite: o par r||s cru.
            var assinatura = chave.SignData(
                material, HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

            return cabecalho + "." + corpo + "." + Base64Url(assinatura);
        }

        return (publica, Assinar);
    }

    private static string Base64Url(byte[] dados) =>
        Convert.ToBase64String(dados).Replace('+', '-').Replace('/', '_').TrimEnd('=');
}
