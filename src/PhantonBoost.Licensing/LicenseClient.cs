using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace PhantonBoost.Licensing;

/// <summary>Resposta boa do servidor.</summary>
public sealed record LicenseGrant
{
    [JsonPropertyName("token")]
    public required string Token { get; init; }

    /// <summary>So vem na troca; nas revalidacoes o app ja tem o dele guardado.</summary>
    [JsonPropertyName("tokenDispositivo")]
    public string? DeviceToken { get; init; }

    [JsonPropertyName("plano")]
    public required string Plan { get; init; }

    /// <summary>Numero da licenca, para o cliente citar no suporte.</summary>
    [JsonPropertyName("numero")]
    public string? Number { get; init; }

    [JsonPropertyName("validoAte")]
    public DateTimeOffset ValidUntil { get; init; }

    [JsonPropertyName("maquinasUsadas")]
    public int MachinesUsed { get; init; }

    [JsonPropertyName("maxMaquinas")]
    public int MaxMachines { get; init; }
}

/// <summary>
/// Por que a chamada nao deu certo.
/// <para>
/// A diferenca entre <see cref="Offline"/>/<see cref="ServerError"/> e o resto e o que
/// mais importa: os dois primeiros sao problema nosso e <b>nao</b> podem invalidar a
/// licenca de quem pagou. Os outros sao recusa de verdade.
/// </para>
/// </summary>
public enum LicenseFailure
{
    /// <summary>
    /// Nenhuma falha. Precisa ser o primeiro membro: o zero e o valor de `default`, e
    /// se Offline ocupasse essa posicao toda resposta de sucesso construida com default
    /// pareceria uma falha de rede - foi exatamente o que aconteceu aqui.
    /// </summary>
    None = 0,

    /// <summary>Sem internet, DNS fora, servidor inalcancavel.</summary>
    Offline,

    /// <summary>O servidor respondeu 5xx ou algo que nao da para interpretar.</summary>
    ServerError,

    /// <summary>A conta entrou, mas nao tem assinatura ativa.</summary>
    NoLicense,

    /// <summary>A autorizacao do navegador nao serviu: venceu, ja foi usada, ou era de outra maquina.</summary>
    AuthorizationFailed,

    Suspended,
    Expired,
    NoSlots,
    UnknownMachine,

    /// <summary>Pedido malformado. Se acontecer, e defeito nosso, nao do usuario.</summary>
    BadRequest
}

public sealed record LicenseResponse(bool Ok, LicenseGrant? Grant, LicenseFailure Failure, string? Message)
{
    public static LicenseResponse Granted(LicenseGrant grant) =>
        new(true, grant, LicenseFailure.None, null);

    public static LicenseResponse Refused(LicenseFailure failure, string? message = null) =>
        new(false, null, failure, message);

    /// <summary>
    /// Falha temporaria: nao ha motivo para tirar o acesso de ninguem. O app segue com
    /// o token que ja tem e tenta de novo depois.
    /// </summary>
    public bool IsTemporary => !Ok && Failure is LicenseFailure.Offline or LicenseFailure.ServerError;
}

/// <summary>
/// Quem e o dono desta maquina, do jeito que o app desenha.
/// <para>
/// So o que vai para a tela. O servidor nao manda e-mail nem numero de licenca aqui
/// de proposito: e a mesma janela de onde sai o print que o cliente manda para um
/// estranho pedindo ajuda.
/// </para>
/// </summary>
public sealed record AccountProfile
{
    [JsonPropertyName("nome")]
    public string? Name { get; init; }

    [JsonPropertyName("avatarUrl")]
    public string? AvatarUrl { get; init; }
}

/// <summary>Conversa com a API de licenca.</summary>
public sealed class LicenseClient
{
    /// <summary>
    /// Curto de proposito. Esta chamada acontece na abertura do app; esperar meio
    /// minuto por um servidor que nao responde e pior que assumir que esta offline e
    /// seguir com o token guardado.
    /// </summary>
    private static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(10);

    private readonly HttpClient _http;

    public LicenseClient(Uri baseAddress, HttpMessageHandler? handler = null)
    {
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.BaseAddress = baseAddress;
        _http.Timeout = Paciencia;
    }

    /// <summary>
    /// Troca o codigo que veio do navegador pelo acesso desta maquina. Acontece uma
    /// unica vez por maquina; dali em diante o app usa o token do dispositivo.
    /// </summary>
    public Task<LicenseResponse> ExchangeAsync(
        string code, string verifier, string fingerprint, CancellationToken ct = default) =>
        PostAsync("api/v1/app/trocar", new Troca(code, verifier, fingerprint), ct);

    public Task<LicenseResponse> HeartbeatAsync(
        string deviceToken, string fingerprint, CancellationToken ct = default) =>
        PostAsync("api/v1/heartbeat", new Dispositivo(deviceToken, fingerprint), ct);

    /// <summary>
    /// Solta a maquina. Nao passa pelo mesmo caminho das outras duas de proposito:
    /// esta rota responde sem token, e tentar ler uma concessao aqui faria toda
    /// desativacao bem-sucedida ser interpretada como erro do servidor.
    /// </summary>
    public Task<LicenseResponse> DeactivateAsync(
        string deviceToken, string fingerprint, CancellationToken ct = default) =>
        PostAsync("api/v1/deactivate", new Dispositivo(deviceToken, fingerprint), ct, esperaToken: false);

    /// <summary>
    /// Busca o nome e a foto da conta.
    /// <para>
    /// Devolve <c>null</c> em qualquer problema, e quem chama nao trata erro: perfil e
    /// enfeite. Sem rede, sem servidor ou com token recusado, o app continua abrindo
    /// com as iniciais que ja tem - derrubar alguem de dentro do programa porque a
    /// foto nao carregou seria absurdo.
    /// </para>
    /// </summary>
    public async Task<AccountProfile?> FetchProfileAsync(
        string deviceToken, string fingerprint, CancellationToken ct = default)
    {
        try
        {
            using var resposta = await _http.PostAsJsonAsync(
                "api/v1/perfil", new Dispositivo(deviceToken, fingerprint), ct);

            return resposta.IsSuccessStatusCode
                ? await resposta.Content.ReadFromJsonAsync<AccountProfile>(ct)
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<LicenseResponse> PostAsync(
        string rota, object corpo, CancellationToken ct, bool esperaToken = true)
    {
        HttpResponseMessage resposta;

        try
        {
            resposta = await _http.PostAsJsonAsync(rota, corpo, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            // Sem rede ou tempo esgotado. Nunca vira recusa de licenca.
            return LicenseResponse.Refused(LicenseFailure.Offline);
        }

        using (resposta)
        {
            if (resposta.IsSuccessStatusCode)
            {
                if (!esperaToken)
                {
                    return new LicenseResponse(true, null, LicenseFailure.None, null);
                }

                try
                {
                    var concedido = await resposta.Content.ReadFromJsonAsync<LicenseGrant>(ct);

                    return concedido is null
                        ? LicenseResponse.Refused(LicenseFailure.ServerError)
                        : LicenseResponse.Granted(concedido);
                }
                catch (Exception)
                {
                    // Resposta 200 com corpo que nao da para ler e defeito do servidor,
                    // nao recusa: tratar como temporario evita derrubar cliente por bug
                    // nosso de implantacao.
                    return LicenseResponse.Refused(LicenseFailure.ServerError);
                }
            }

            if ((int)resposta.StatusCode >= 500)
            {
                return LicenseResponse.Refused(LicenseFailure.ServerError);
            }

            /*
             * Resposta que nao e JSON nao veio do nosso servidor.
             *
             * Entre o app e a API existe rede de empresa, portal de hotel, antivirus
             * com inspecao e a propria protecao contra excesso de trafego da
             * hospedagem - todos respondem HTML com codigo de erro. Tratar isso como
             * recusa de licenca culparia o cliente por algo que nao e dele.
             *
             * Ja aconteceu aqui: a mitigacao automatica da Vercel passou a desafiar o
             * IP desta maquina, e o log so dizia "403 Forbidden" - sem contar que a
             * resposta era uma pagina de desafio, e nao a nossa API.
             */
            var tipo = resposta.Content.Headers.ContentType?.MediaType;

            if (tipo is not null && !tipo.Contains("json", StringComparison.OrdinalIgnoreCase))
            {
                return LicenseResponse.Refused(
                    LicenseFailure.ServerError,
                    $"A resposta nao veio do servidor de licenca ({(int)resposta.StatusCode}, "
                    + $"{tipo}). Algo na rede respondeu no lugar dele.");
            }

            Recusa? recusa = null;

            try
            {
                recusa = await resposta.Content.ReadFromJsonAsync<Recusa>(ct);
            }
            catch (Exception)
            {
                // Sem corpo legivel; o codigo HTTP ainda diz alguma coisa.
            }

            return LicenseResponse.Refused(Traduzir(recusa?.Codigo, resposta.StatusCode), recusa?.Mensagem);
        }
    }

    /// <summary>
    /// Converte o codigo do servidor no motivo que o app entende.
    /// <para>
    /// A decisao e sempre pelo <b>codigo</b>, nunca pelo texto: mensagem muda com
    /// revisao de redacao e com traducao, e logica presa a texto quebra em silencio na
    /// primeira correcao de portugues.
    /// </para>
    /// </summary>
    private static LicenseFailure Traduzir(string? codigo, HttpStatusCode http) => codigo switch
    {
        "sem-licenca" => LicenseFailure.NoLicense,
        "codigo-invalido" or "codigo-expirado" or "codigo-usado" or "outra-maquina"
            => LicenseFailure.AuthorizationFailed,
        "licenca-suspensa" => LicenseFailure.Suspended,
        "licenca-vencida" => LicenseFailure.Expired,
        "sem-vagas" => LicenseFailure.NoSlots,
        "maquina-desconhecida" => LicenseFailure.UnknownMachine,
        "pedido-invalido" or "corpo-invalido" => LicenseFailure.BadRequest,
        _ => LicenseFailure.ServerError
    };

    private sealed record Troca(
        [property: JsonPropertyName("codigo")] string Codigo,
        [property: JsonPropertyName("verificador")] string Verificador,
        [property: JsonPropertyName("impressaoDigital")] string ImpressaoDigital);

    private sealed record Dispositivo(
        [property: JsonPropertyName("tokenDispositivo")] string TokenDispositivo,
        [property: JsonPropertyName("impressaoDigital")] string ImpressaoDigital);

    private sealed record Recusa(
        [property: JsonPropertyName("codigo")] string? Codigo,
        [property: JsonPropertyName("mensagem")] string? Mensagem);
}
