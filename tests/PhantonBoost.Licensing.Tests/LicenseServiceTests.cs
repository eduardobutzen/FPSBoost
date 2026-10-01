using System.Net;
using System.Text;
using System.Text.Json;
using PhantonBoost.Licensing;
using Xunit;

namespace PhantonBoost.Licensing.Tests;

/// <summary>
/// O fluxo do app desktop, contra um servidor falso.
/// <para>
/// A regra que estes testes existem para proteger: <b>falha nossa nunca tira o acesso
/// de quem pagou</b>. Servidor fora do ar e internet caida sao os dois casos que, se
/// tratados como recusa, transformariam um problema nosso em cliente irritado pedindo
/// reembolso.
/// </para>
/// </summary>
public sealed class LicenseServiceTests : IDisposable
{
    private const string TOKEN_DISPOSITIVO = "token-de-dispositivo-para-teste";

    private readonly ServidorFalso _servidor = new();
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "pb-licenca", Guid.NewGuid().ToString("N"));

    private readonly (string Publica, Func<string, DateTimeOffset, string> Assinar) _par = TokenDeTeste.NovoPar();

    /// <summary>Token para ESTA maquina, valido agora. E o que o fluxo real recebe.</summary>
    private string TokenBom =>
        _par.Assinar(MachineFingerprint.Current(), DateTimeOffset.UtcNow.AddDays(7));

    private string TokenVencido =>
        _par.Assinar(MachineFingerprint.Current(), DateTimeOffset.UtcNow.AddDays(-1));

    private LicenseStore Guarda => new(Path.Combine(_pasta, "licenca.json"));

    private LicenseService Servico(IReadOnlyList<string>? chaves = null) =>
        new(new LicenseClient(_servidor.Endereco), Guarda, chaves ?? [_par.Publica],
            new BrowserAuthorization(_servidor.Endereco));

    /// <summary>Deixa o app no estado de quem ja autorizou esta maquina.</summary>
    private void JaAutorizado(string? token = null) =>
        Guarda.Write(new StoredLicense
        {
            DeviceToken = TOKEN_DISPOSITIVO,
            Token = token ?? TokenBom,
            LastCheck = DateTimeOffset.UtcNow,
        });

    public void Dispose()
    {
        _servidor.Dispose();

        try
        {
            Directory.Delete(_pasta, recursive: true);
        }
        catch (Exception)
        {
            // Pasta temporaria travada nao pode derrubar a suite.
        }
    }

    // ---------------------------------------------------------------- estado inicial

    [Fact]
    public void Sem_licenca_guardada_pede_autorizacao()
    {
        var estado = Servico().Check();

        Assert.Equal(LicenseState.NeedsActivation, estado.State);
        Assert.False(estado.CanUseApp);
    }

    [Fact]
    public void Com_token_valido_o_app_abre()
    {
        JaAutorizado();

        Assert.True(Servico().Check().CanUseApp);
    }

    // ---------------------------------------------------------------- o que mais importa

    /// <summary>
    /// Servidor fora do ar. Se isto virasse recusa, uma implantacao ruim nossa
    /// derrubaria todos os clientes ao mesmo tempo.
    /// </summary>
    [Fact]
    public async Task Servidor_fora_do_ar_nao_derruba_quem_ja_estava_ativo()
    {
        JaAutorizado();
        _servidor.Responder(HttpStatusCode.InternalServerError, """{"ok":false}""");

        var estado = await Servico().RefreshAsync(force: true);

        Assert.Equal(LicenseState.Active, estado.State);
        Assert.NotNull(Guarda.Read());
    }

    /// <summary>Internet caida: mesmo raciocinio, causa diferente.</summary>
    [Fact]
    public async Task Sem_internet_nao_derruba_quem_ja_estava_ativo()
    {
        JaAutorizado();
        _servidor.Dispose();   // some com o servidor

        var estado = await Servico().RefreshAsync(force: true);

        Assert.Equal(LicenseState.Active, estado.State);
        Assert.NotNull(Guarda.Read());
    }

    /// <summary>
    /// Cancelamento, ao contrario, e recusa de verdade: o servidor falou, e o arquivo
    /// local tem que sair.
    /// </summary>
    [Fact]
    public async Task Cancelamento_apaga_a_licenca_guardada()
    {
        JaAutorizado();

        _servidor.Responder(HttpStatusCode.Forbidden,
            """{"ok":false,"codigo":"licenca-suspensa","mensagem":"Esta licenca foi cancelada."}""");

        var estado = await Servico().RefreshAsync(force: true);

        Assert.Equal(LicenseState.Refused, estado.State);
        Assert.Null(Guarda.Read());
    }

    [Fact]
    public async Task Maquina_solta_em_outro_lugar_apaga_a_licenca()
    {
        JaAutorizado();

        _servidor.Responder(HttpStatusCode.Forbidden,
            """{"ok":false,"codigo":"maquina-desconhecida","mensagem":"Autorize de novo."}""");

        var estado = await Servico().RefreshAsync(force: true);

        Assert.Equal(LicenseState.Refused, estado.State);
        Assert.Null(Guarda.Read());
    }

    [Fact]
    public async Task Revalidacao_renova_o_token_guardado()
    {
        JaAutorizado(TokenVencido);

        var novo = TokenBom;
        _servidor.Responder(HttpStatusCode.OK, Concessao(novo));

        var estado = await Servico().RefreshAsync(force: true);

        Assert.Equal(LicenseState.Active, estado.State);
        Assert.Equal(novo, Guarda.Read()!.Token);

        // O token do dispositivo nao muda na revalidacao: ele e a credencial fixa.
        Assert.Equal(TOKEN_DISPOSITIVO, Guarda.Read()!.DeviceToken);
    }

    [Fact]
    public async Task Nao_revalida_antes_da_hora()
    {
        JaAutorizado();

        var antes = _servidor.Chamadas;
        await Servico().RefreshAsync();

        // Sem force e dentro do intervalo, nem toca na rede: revalidar a cada abertura
        // seria trafego a toa e um ponto de falha desnecessario.
        Assert.Equal(antes, _servidor.Chamadas);
    }

    // ---------------------------------------------------------------- token

    [Fact]
    public void Token_vencido_pede_internet_e_nao_acusa_cancelamento()
    {
        JaAutorizado(TokenVencido);

        var estado = Servico().Check();

        // A diferenca entre "sua conexao caiu" e "sua licenca foi cancelada" e enorme
        // para quem pagou, e aqui o app ainda nao sabe qual dos dois e.
        Assert.Equal(LicenseState.NeedsInternet, estado.State);
        Assert.Contains("internet", estado.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Token_de_outro_servidor_pede_autorizacao()
    {
        JaAutorizado();

        Assert.Equal(
            LicenseState.NeedsActivation,
            Servico([OutraPublica]).Check().State);
    }

    [Fact]
    public void Arquivo_corrompido_equivale_a_nao_ter_licenca()
    {
        Directory.CreateDirectory(_pasta);
        File.WriteAllText(Path.Combine(_pasta, "licenca.json"), "{ isto nao e json", Encoding.UTF8);

        Assert.Equal(LicenseState.NeedsActivation, Servico().Check().State);
    }

    // ---------------------------------------------------------------- soltar

    [Fact]
    public async Task Soltar_a_maquina_limpa_o_disco()
    {
        JaAutorizado();
        _servidor.Responder(HttpStatusCode.OK, """{"ok":true,"vagasLivres":2}""");

        Assert.True(await Servico().DeactivateAsync());
        Assert.Null(Guarda.Read());
    }

    /// <summary>
    /// Sem internet, a desativacao nao acontece de mentira: apagar so o arquivo local
    /// deixaria a vaga presa no servidor e o cliente sem como soltar pelo app.
    /// </summary>
    [Fact]
    public async Task Soltar_sem_internet_nao_finge_que_deu_certo()
    {
        JaAutorizado();
        _servidor.Dispose();

        Assert.False(await Servico().DeactivateAsync());
        Assert.NotNull(Guarda.Read());
    }

    // ---------------------------------------------------------------- autorizacao

    /// <summary>
    /// A autorizacao pelo navegador nao e exercitada aqui: ela abre o navegador de
    /// verdade do usuario, e um teste que faz isso deixaria janelas abertas pela
    /// maquina de quem roda a suite. O que da para fechar sem efeito colateral - o
    /// endereco montado e a checagem do estado de volta - esta em
    /// <see cref="BrowserAuthorizationTests"/>.
    /// </summary>
    [Fact]
    public async Task Sem_fluxo_de_navegador_configurado_a_falha_e_explicita()
    {
        var semNavegador = new LicenseService(
            new LicenseClient(_servidor.Endereco), Guarda, [_par.Publica]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => semNavegador.AuthorizeAsync());
    }

    // ----------------------------------------------------------------

    private static string Concessao(string token) =>
        JsonSerializer.Serialize(new
        {
            ok = true,
            token,
            tokenDispositivo = TOKEN_DISPOSITIVO,
            plano = "anual",
            numero = "PB-TEST-0000-0000-0000",
            validoAte = DateTimeOffset.UtcNow.AddDays(7),
            maquinasUsadas = 1,
            maxMaquinas = 2,
        });

    /// <summary>Chave publica de outro par, para o caso de token de outro servidor.</summary>
    private const string OutraPublica =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEjrB9vT1nSN5Kq2K8pQ0JbF5F4aQ8"
        + "n1hQ4sLQ9vJ3qXk1pZ7nE2mY5cT8xW0rV6bN3dH9jK4sA1gF7uP2oQ==";

    /// <summary>Servidor HTTP de verdade, em porta livre. Sem simulacao de HttpClient.</summary>
    // ---------------------------------------------------------------- perfil

    /// <summary>
    /// O nome e a foto que a janela mostra.
    /// <para>
    /// Antes o app cumprimentava pelo usuario do Windows: quem assinava como
    /// "Eduardo" via "Ola, dudub". Agora vem da conta.
    /// </para>
    /// </summary>
    [Fact]
    public async Task Perfil_traz_nome_e_foto_da_conta()
    {
        JaAutorizado();
        _servidor.Responder(HttpStatusCode.OK,
            """{"ok":true,"nome":"Eduardo","avatarUrl":"https://exemplo.invalido/f.png"}""");

        var perfil = await Servico().ProfileAsync();

        Assert.Equal("Eduardo", perfil?.Name);
        Assert.Equal("https://exemplo.invalido/f.png", perfil?.AvatarUrl);
    }

    /// <summary>Conta sem foto escolhida: nome sim, retrato nao.</summary>
    [Fact]
    public async Task Perfil_sem_foto_devolve_nome_e_nulo()
    {
        JaAutorizado();
        _servidor.Responder(HttpStatusCode.OK, """{"ok":true,"nome":"Eduardo","avatarUrl":null}""");

        var perfil = await Servico().ProfileAsync();

        Assert.Equal("Eduardo", perfil?.Name);
        Assert.Null(perfil?.AvatarUrl);
    }

    /// <summary>
    /// Perfil e enfeite: servidor fora do ar nao pode virar excecao na abertura do
    /// app. Devolve nulo e a janela segue com o que ja tinha.
    /// </summary>
    [Fact]
    public async Task Perfil_com_servidor_fora_do_ar_nao_lanca()
    {
        JaAutorizado();
        _servidor.Dispose();

        Assert.Null(await Servico().ProfileAsync());
    }

    /// <summary>Token recusado tambem e silencio, nao excecao.</summary>
    [Fact]
    public async Task Perfil_recusado_devolve_nulo()
    {
        JaAutorizado();
        _servidor.Responder(HttpStatusCode.Unauthorized,
            """{"ok":false,"codigo":"dispositivo-invalido"}""");

        Assert.Null(await Servico().ProfileAsync());
    }

    /// <summary>Maquina nunca autorizada: nem chega a perguntar ao servidor.</summary>
    [Fact]
    public async Task Perfil_sem_licenca_guardada_nao_chama_o_servidor()
    {
        var antes = _servidor.Chamadas;

        Assert.Null(await Servico().ProfileAsync());
        Assert.Equal(antes, _servidor.Chamadas);
    }
    // ---------------------------------------------------------------- rede no meio

    /// <summary>
    /// Resposta em HTML nao e recusa de licenca.
    /// <para>
    /// Rede de empresa, portal de hotel e a protecao contra excesso de trafego da
    /// hospedagem respondem uma pagina com codigo de erro. Se isso virasse recusa,
    /// um cliente pagando atras de um proxy perderia o acesso por culpa da rede dele.
    /// </para>
    /// </summary>
    [Fact]
    public async Task Pagina_de_desafio_e_falha_temporaria_nao_recusa()
    {
        JaAutorizado();
        _servidor.ResponderHtml(HttpStatusCode.Forbidden, "<!DOCTYPE html><html>desafio</html>");

        var antes = Servico().Check();
        var depois = await Servico().RefreshAsync(force: true);

        // O acesso continua: o token em disco ainda vale.
        Assert.True(antes.CanUseApp);
        Assert.True(depois.CanUseApp);
    }

    /// <summary>A mensagem precisa dizer que a resposta nao veio do servidor.</summary>
    [Fact]
    public async Task Pagina_de_desafio_diz_que_nao_veio_do_servidor()
    {
        _servidor.ResponderHtml(HttpStatusCode.Forbidden, "<!DOCTYPE html><html>desafio</html>");

        var cliente = new LicenseClient(_servidor.Endereco);
        var r = await cliente.HeartbeatAsync("token-qualquer", MachineFingerprint.Current());

        Assert.False(r.Ok);
        Assert.True(r.IsTemporary);
        Assert.Contains("nao veio do servidor", r.Message ?? "");
    }

    private sealed class ServidorFalso : IDisposable
    {
        private readonly HttpListener _escuta = new();
        private readonly CancellationTokenSource _parar = new();

        private HttpStatusCode _codigo = HttpStatusCode.OK;
        private string _corpo = "{}";
        private string _tipo = "application/json";
        private bool _morto;

        public int Chamadas { get; private set; }

        public Uri Endereco { get; }

        public ServidorFalso()
        {
            var porta = PortaLivre();
            Endereco = new Uri($"http://127.0.0.1:{porta}/");

            _escuta.Prefixes.Add(Endereco.ToString());
            _escuta.Start();

            _ = Task.Run(Atender);
        }

        public void Responder(HttpStatusCode codigo, string corpo)
        {
            _codigo = codigo;
            _corpo = corpo;
            _tipo = "application/json";
        }

        /// <summary>Responde HTML, como faz quem esta no meio do caminho.</summary>
        public void ResponderHtml(HttpStatusCode codigo, string corpo)
        {
            _codigo = codigo;
            _corpo = corpo;
            _tipo = "text/html";
        }

        private async Task Atender()
        {
            while (!_parar.IsCancellationRequested)
            {
                HttpListenerContext contexto;

                try
                {
                    contexto = await _escuta.GetContextAsync();
                }
                catch (Exception)
                {
                    return;
                }

                Chamadas++;

                var dados = Encoding.UTF8.GetBytes(_corpo);

                contexto.Response.StatusCode = (int)_codigo;
                contexto.Response.ContentType = _tipo;
                contexto.Response.ContentLength64 = dados.Length;

                await contexto.Response.OutputStream.WriteAsync(dados);
                contexto.Response.Close();
            }
        }

        private static int PortaLivre()
        {
            using var sonda = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            sonda.Start();

            var porta = ((IPEndPoint)sonda.LocalEndpoint).Port;
            sonda.Stop();

            return porta;
        }

        public void Dispose()
        {
            if (_morto)
            {
                return;
            }

            _morto = true;
            _parar.Cancel();

            try
            {
                _escuta.Stop();
                _escuta.Close();
            }
            catch (Exception)
            {
                // Ja parado.
            }
        }
    }
}
