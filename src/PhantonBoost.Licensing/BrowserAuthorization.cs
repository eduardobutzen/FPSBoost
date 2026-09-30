using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace PhantonBoost.Licensing;

/// <param name="Code">Codigo de uso unico, trocado em seguida pelo acesso.</param>
/// <param name="Verifier">O segredo que nunca passou pela barra de enderecos.</param>
public sealed record Authorization(string Code, string Verifier);

public enum AuthorizationOutcome
{
    Approved,

    /// <summary>O cliente fechou o navegador ou desistiu.</summary>
    Cancelled,

    /// <summary>Demorou demais. O ouvinte nao pode ficar aberto para sempre.</summary>
    TimedOut,

    /// <summary>A resposta nao bateu com o pedido. Trata-se como ataque, nao como erro.</summary>
    Mismatch,

    /// <summary>Nao foi possivel abrir o navegador ou escutar a porta.</summary>
    Failed
}

public sealed record AuthorizationResult(AuthorizationOutcome Outcome, Authorization? Authorization);

/// <summary>
/// Autorizacao da maquina pelo navegador.
/// <para>
/// O app nao tem formulario de login, e isso e a escolha central: assim ele funciona
/// com qualquer forma de entrar que o site ofereca - e-mail, Discord, Google - sem
/// mudar uma linha, e <b>nunca ve a senha do cliente</b>.
/// </para>
/// <para>
/// O caminho: o app sorteia um segredo, escuta numa porta local, manda o cliente ao
/// site, e o site devolve o navegador para essa porta com um codigo de uso unico. O
/// codigo sozinho nao vale nada, porque a troca tambem exige o segredo.
/// </para>
/// </summary>
public sealed class BrowserAuthorization(Uri siteBaseAddress)
{
    /// <summary>
    /// Quanto tempo o ouvinte espera. Generoso porque o cliente pode precisar criar
    /// conta e confirmar e-mail no meio do caminho, mas nao infinito: porta aberta sem
    /// ninguem esperando e superficie a toa.
    /// </summary>
    public static readonly TimeSpan Paciencia = TimeSpan.FromMinutes(10);

    /// <summary>Faz o caminho inteiro e devolve o que o app precisa para trocar.</summary>
    public async Task<AuthorizationResult> RequestAsync(
        string fingerprint,
        string? nickname = null,
        CancellationToken ct = default)
    {
        var verificador = Sortear();
        var estado = Sortear();

        HttpListener escuta;
        int porta;

        try
        {
            porta = PortaLivre();
            escuta = new HttpListener();

            // So a maquina local. O prefixo com 127.0.0.1 nao exige privilegio de
            // administrador nem abre nada para a rede.
            escuta.Prefixes.Add($"http://127.0.0.1:{porta}/");
            escuta.Start();
        }
        catch (Exception)
        {
            return new AuthorizationResult(AuthorizationOutcome.Failed, null);
        }

        using (escuta)
        {
            if (!Abrir(Endereco(porta, verificador, estado, fingerprint, nickname)))
            {
                return new AuthorizationResult(AuthorizationOutcome.Failed, null);
            }

            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(Paciencia);

            HttpListenerContext contexto;

            try
            {
                contexto = await escuta.GetContextAsync().WaitAsync(limite.Token);
            }
            catch (OperationCanceledException)
            {
                return new AuthorizationResult(
                    ct.IsCancellationRequested
                        ? AuthorizationOutcome.Cancelled
                        : AuthorizationOutcome.TimedOut,
                    null);
            }
            catch (Exception)
            {
                return new AuthorizationResult(AuthorizationOutcome.Failed, null);
            }

            var parametros = contexto.Request.QueryString;
            var codigo = parametros["codigo"];
            var estadoRecebido = parametros["estado"];

            // O estado amarra a resposta ao pedido. Sem ele, um site aberto noutra aba
            // poderia chamar esta porta e injetar um codigo que o app nao pediu.
            var confere = codigo is { Length: > 0 }
                          && estadoRecebido is { Length: > 0 }
                          && CryptographicOperations.FixedTimeEquals(
                              Encoding.UTF8.GetBytes(estadoRecebido),
                              Encoding.UTF8.GetBytes(estado));

            await Responder(contexto, confere);

            return confere
                ? new AuthorizationResult(
                    AuthorizationOutcome.Approved, new Authorization(codigo!, verificador))
                : new AuthorizationResult(AuthorizationOutcome.Mismatch, null);
        }
    }

    private Uri Endereco(
        int porta, string verificador, string estado, string fingerprint, string? apelido)
    {
        var parametros = new Dictionary<string, string?>
        {
            ["porta"] = porta.ToString(),
            // Vai o hash do segredo, nunca o segredo: a URL fica no historico do
            // navegador e pode passar por extensao instalada.
            ["desafio"] = Desafio(verificador),
            ["estado"] = estado,
            ["maquina"] = fingerprint,
            ["apelido"] = apelido,
        };

        var consulta = string.Join("&", parametros
            .Where(p => !string.IsNullOrEmpty(p.Value))
            .Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value!)}"));

        return new Uri(siteBaseAddress, $"app/autorizar?{consulta}");
    }

    private static string Sortear() =>
        Base64Url(RandomNumberGenerator.GetBytes(32));

    private static string Desafio(string verificador) =>
        Base64Url(SHA256.HashData(Encoding.UTF8.GetBytes(verificador)));

    private static string Base64Url(byte[] dados) =>
        Convert.ToBase64String(dados).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>Pede ao sistema uma porta que ninguem esteja usando.</summary>
    private static int PortaLivre()
    {
        using var sonda = new TcpListener(IPAddress.Loopback, 0);
        sonda.Start();

        var porta = ((IPEndPoint)sonda.LocalEndpoint).Port;
        sonda.Stop();

        return porta;
    }

    private static bool Abrir(Uri endereco)
    {
        try
        {
            // UseShellExecute abre no navegador padrao do usuario. Sem isso o Windows
            // tentaria executar a URL como programa.
            Process.Start(new ProcessStartInfo(endereco.ToString()) { UseShellExecute = true });

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// A pagina que o cliente ve no navegador ao voltar. Curta e sem depender de nada
    /// externo: ela e servida pela propria maquina e precisa aparecer inteira mesmo
    /// sem internet.
    /// </summary>
    private static async Task Responder(HttpListenerContext contexto, bool deuCerto)
    {
        var titulo = deuCerto ? "Computador autorizado" : "Nao deu certo";

        var recado = deuCerto
            ? "Pode fechar esta aba e voltar ao PhantonBoost."
            : "A resposta nao bateu com o pedido. Feche esta aba e tente de novo pelo app.";

        var html = $$"""
            <!doctype html>
            <html lang="pt-BR"><head><meta charset="utf-8">
            <title>PhantonBoost</title>
            <style>
              body { background:#141414; color:#fafafa; font-family:Segoe UI,system-ui,sans-serif;
                     display:grid; place-items:center; height:100vh; margin:0; }
              div { text-align:center; max-width:28rem; padding:2rem; }
              h1 { font-size:1.4rem; margin:0 0 .5rem; }
              p { color:#a3a3a3; margin:0; line-height:1.5; }
            </style></head>
            <body><div><h1>{{titulo}}</h1><p>{{recado}}</p></div></body></html>
            """;

        var dados = Encoding.UTF8.GetBytes(html);

        contexto.Response.StatusCode = deuCerto ? 200 : 400;
        contexto.Response.ContentType = "text/html; charset=utf-8";
        contexto.Response.ContentLength64 = dados.Length;

        try
        {
            await contexto.Response.OutputStream.WriteAsync(dados);
            contexto.Response.Close();
        }
        catch (Exception)
        {
            // O cliente pode ter fechado a aba antes de a resposta sair. A autorizacao
            // ja veio; nao ha motivo para falhar por causa da pagina de cortesia.
        }
    }
}
