using System.Text.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Licensing;
using Xunit;

namespace PhantonBoost.Licensing.Tests;

/// <summary>
/// O token de licenca e assinado em TypeScript, no servidor, e conferido aqui em C#.
/// Sao duas implementacoes do mesmo formato, e duas implementacoes sempre divergem com
/// o tempo - a diferenca chega ao usuario como "minha licenca parou de funcionar", sem
/// erro nenhum no log dos dois lados.
/// <para>
/// Por isso estes testes leem <c>fixtures/vetores.json</c>, o mesmo arquivo que os
/// testes do projeto web leem. Ele e gerado pelo servidor com <c>npm run vetores</c>.
/// Se alguem mexer no formato so de um lado, um dos dois conjuntos quebra na hora.
/// </para>
/// </summary>
public sealed class LicenseTokenTests
{
    private static readonly Vetores Dados = Carregar();

    private static IReadOnlyList<string> Chave => [Dados.Publica];

    private static DateTimeOffset Agora => DateTimeOffset.FromUnixTimeSeconds(Dados.AgoraUnix);

    [Fact]
    public void Aceita_o_token_que_o_servidor_assinou()
    {
        var r = LicenseToken.Verify(Dados.Valido, Chave, "maquina-de-teste", Agora);

        Assert.True(r.Valid, $"Recusou um token legitimo: {r.Rejection}");
        Assert.Equal("lic_vetor", r.Claims!.Subject);
        Assert.Equal("anual", r.Claims.Plan);
        Assert.Equal("maquina-de-teste", r.Claims.Fingerprint);
    }

    /// <summary>
    /// O servidor emite a assinatura como par r||s cru, que e o que o WebCrypto produz.
    /// Este teste fixa esse formato: se um dos dois lados passar a falar DER, a
    /// assinatura deixa de conferir e em producao toda licenca legitima seria recusada
    /// sem excecao nenhuma - apenas "licenca invalida".
    /// </summary>
    [Fact]
    public void O_formato_da_assinatura_do_WebCrypto_e_entendido()
    {
        var r = LicenseToken.Verify(Dados.Valido, Chave, now: Agora);

        Assert.NotEqual(LicenseRejection.Signature, r.Rejection);
    }

    [Fact]
    public void Recusa_token_adulterado()
    {
        // O corpo foi trocado para um plano que nunca foi vendido, mantendo a
        // assinatura original. E a fraude mais obvia que existe.
        var r = LicenseToken.Verify(Dados.Adulterado, Chave, now: Agora);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.Signature, r.Rejection);
        Assert.Null(r.Claims);
    }

    [Fact]
    public void Recusa_token_vencido()
    {
        var r = LicenseToken.Verify(Dados.Expirado, Chave, now: Agora);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.Expired, r.Rejection);
    }

    [Fact]
    public void Recusa_token_emitido_para_outra_maquina()
    {
        var r = LicenseToken.Verify(Dados.Valido, Chave, "outra-maquina", Agora);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.OtherMachine, r.Rejection);
    }

    [Fact]
    public void Recusa_token_de_outro_servidor()
    {
        // Chave publica valida, mas de outro par: e o caso de alguem montar o proprio
        // servidor de licenca e apontar o app para ele.
        const string outraChave =
            "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEjrB9vT1nSN5Kq2K8pQ0JbF5F4aQ8"
            + "n1hQ4sLQ9vJ3qXk1pZ7nE2mY5cT8xW0rV6bN3dH9jK4sA1gF7uP2oQ==";

        var r = LicenseToken.Verify(Dados.Valido, [outraChave], now: Agora);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.Signature, r.Rejection);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nao-e-token")]
    [InlineData("so.duas")]
    [InlineData("a.b.c.d")]
    [InlineData("!!!.###.$$$")]
    public void Recusa_texto_que_nem_e_token(string lixo)
    {
        var r = LicenseToken.Verify(lixo, Chave, now: Agora);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.Malformed, r.Rejection);
    }

    /// <summary>
    /// A rotacao de chave precisa funcionar sem derrubar quem ainda tem token antigo:
    /// durante a troca o app carrega as duas publicas e qualquer uma serve.
    /// </summary>
    [Fact]
    public void Aceita_quando_uma_das_chaves_da_rotacao_confere()
    {
        var comChaveVelhaPrimeiro = new[]
        {
            "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEjrB9vT1nSN5Kq2K8pQ0JbF5F4aQ8"
            + "n1hQ4sLQ9vJ3qXk1pZ7nE2mY5cT8xW0rV6bN3dH9jK4sA1gF7uP2oQ==",
            Dados.Publica
        };

        Assert.True(LicenseToken.Verify(Dados.Valido, comChaveVelhaPrimeiro, now: Agora).Valid);
    }

    /// <summary>
    /// Relogio errado e comum em maquina de usuario. Recusar licenca boa por dois
    /// minutos de diferenca viraria chamado de suporte sem causa real.
    /// </summary>
    [Fact]
    public void Tolera_pequena_diferenca_de_relogio()
    {
        var doisMinutosDepoisDeVencer = DateTimeOffset.FromUnixTimeSeconds(Dados.AgoraUnix)
            .AddDays(7).AddMinutes(2);

        Assert.True(LicenseToken.Verify(Dados.Valido, Chave, now: doisMinutosDepoisDeVencer).Valid);
    }

    [Fact]
    public void Mas_nao_tolera_diferenca_grande()
    {
        var umaHoraDepoisDeVencer = DateTimeOffset.FromUnixTimeSeconds(Dados.AgoraUnix)
            .AddDays(7).AddHours(1);

        var r = LicenseToken.Verify(Dados.Valido, Chave, now: umaHoraDepoisDeVencer);

        Assert.False(r.Valid);
        Assert.Equal(LicenseRejection.Expired, r.Rejection);
    }

    // ----------------------------------------------------------------------

    private static Vetores Carregar()
    {
        var caminho = Path.Combine(AppContext.BaseDirectory, "fixtures", "vetores.json");

        Assert.True(File.Exists(caminho),
            $"Vetores nao encontrados em {caminho}. Rode `npm run vetores` no projeto web.");

        return JsonSerializer.Deserialize<Vetores>(File.ReadAllText(caminho))!;
    }

    private sealed record Vetores
    {
        [JsonPropertyName("publica")]
        public required string Publica { get; init; }

        [JsonPropertyName("agora")]
        public long AgoraUnix { get; init; }

        [JsonPropertyName("valido")]
        public required string Valido { get; init; }

        [JsonPropertyName("adulterado")]
        public required string Adulterado { get; init; }

        [JsonPropertyName("expirado")]
        public required string Expirado { get; init; }
    }
}
