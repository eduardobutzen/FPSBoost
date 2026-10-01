namespace PhantonBoost.Licensing;

/// <summary>Em que pe esta a licenca desta maquina.</summary>
public enum LicenseState
{
    /// <summary>Nunca foi ativada aqui. A tela pede a chave.</summary>
    NeedsActivation,

    /// <summary>Token valido. O app abre.</summary>
    Active,

    /// <summary>
    /// O token venceu e nao deu para renovar por falta de internet. O app abre mesmo
    /// assim? Nao - mas a mensagem diz que e conexao, nao cancelamento, porque a
    /// diferenca e enorme para quem pagou.
    /// </summary>
    NeedsInternet,

    /// <summary>O servidor recusou: cancelada, vencida ou maquina solta.</summary>
    Refused
}

public sealed record LicenseStatus(LicenseState State, LicenseClaims? Claims, string? Message)
{
    public bool CanUseApp => State == LicenseState.Active;
}

/// <summary>
/// Junta as pecas: o que esta guardado em disco, o que o servidor diz e o que o
/// verificador aceita.
/// <para>
/// A regra que governa tudo aqui: <b>falha nossa nunca tira o acesso de quem pagou</b>.
/// Servidor fora do ar, internet caida, resposta ilegivel - em todos esses casos o app
/// continua com o token que ja tem, ate ele vencer de verdade.
/// </para>
/// </summary>
public sealed class LicenseService(
    LicenseClient client,
    LicenseStore store,
    IReadOnlyList<string> publicKeys,
    BrowserAuthorization? browser = null)
{
    /// <summary>
    /// De quanto em quanto tempo revalidar. Menor que a validade do token de proposito:
    /// da varias chances de renovar antes de ele vencer, entao uma semana de internet
    /// instavel nao derruba ninguem.
    /// </summary>
    public static readonly TimeSpan IntervaloDeRevalidacao = TimeSpan.FromHours(24);

    /// <summary>
    /// A identificacao desta maquina, ou <c>null</c> quando ela nao foi autorizada.
    /// <para>
    /// Exposta porque o atualizador precisa dela: o feed de versoes e autenticado por
    /// dispositivo, para que uma licenca cancelada pare de receber atualizacao. Ela ja
    /// atravessa a rede em toda revalidacao - o que nao pode e aparecer em log ou em
    /// tela, e por isso nada aqui a imprime.
    /// </para>
    /// </summary>
    public string? DeviceToken => store.Read()?.DeviceToken;

    /// <summary>
    /// Estado atual, sem falar com o servidor. Roda na abertura do app e precisa ser
    /// instantanea.
    /// </summary>
    public LicenseStatus Check(DateTimeOffset? now = null)
    {
        var guardada = store.Read();

        if (guardada is null)
        {
            return new LicenseStatus(LicenseState.NeedsActivation, null, null);
        }

        var conferido = LicenseToken.Verify(
            guardada.Token, publicKeys, MachineFingerprint.Current(), now);

        if (conferido.Valid)
        {
            return new LicenseStatus(LicenseState.Active, conferido.Claims, null);
        }

        return conferido.Rejection switch
        {
            LicenseRejection.Expired => new LicenseStatus(
                LicenseState.NeedsInternet, null,
                "Precisamos confirmar sua assinatura. Conecte a internet e abra o app de novo."),

            LicenseRejection.OtherMachine => new LicenseStatus(
                LicenseState.NeedsActivation, null,
                "Esta licenca foi autorizada em outro computador. Autorize este aqui para continuar."),

            // Assinatura invalida ou arquivo estragado: pedir a chave de novo e o
            // caminho mais curto para o cliente voltar a usar.
            _ => new LicenseStatus(LicenseState.NeedsActivation, null, null)
        };
    }

    /// <summary>
    /// Autoriza esta maquina pelo navegador.
    /// <para>
    /// Abre o site, espera o cliente entrar e aprovar, e troca o codigo que volta pelo
    /// acesso. O app nunca ve a senha - e por isso funciona com Discord e Google sem
    /// mudar nada aqui.
    /// </para>
    /// </summary>
    public async Task<LicenseStatus> AuthorizeAsync(CancellationToken ct = default)
    {
        if (browser is null)
        {
            throw new InvalidOperationException("Fluxo de navegador nao configurado.");
        }

        var pedido = await browser.RequestAsync(
            MachineFingerprint.Current(), Environment.MachineName, ct);

        if (pedido.Outcome != AuthorizationOutcome.Approved || pedido.Authorization is null)
        {
            return new LicenseStatus(LicenseState.NeedsActivation, null, Recado(pedido.Outcome));
        }

        var resposta = await client.ExchangeAsync(
            pedido.Authorization.Code,
            pedido.Authorization.Verifier,
            MachineFingerprint.Current(),
            ct);

        if (resposta is { Ok: true, Grant.DeviceToken: { } token })
        {
            return Guardar(token, resposta);
        }

        if (resposta.IsTemporary)
        {
            return new LicenseStatus(
                LicenseState.NeedsInternet, null,
                "Nao conseguimos falar com o servidor agora. Tente de novo em alguns minutos.");
        }

        return new LicenseStatus(
            LicenseState.Refused, null, resposta.Message ?? Padrao(resposta.Failure));
    }

    private static string? Recado(AuthorizationOutcome desfecho) => desfecho switch
    {
        AuthorizationOutcome.Cancelled => null,
        AuthorizationOutcome.TimedOut =>
            "A autorizacao demorou demais e foi cancelada. Tente de novo.",
        AuthorizationOutcome.Mismatch =>
            "A resposta do navegador nao bateu com o pedido. Tente de novo.",
        AuthorizationOutcome.Failed =>
            "Nao foi possivel abrir o navegador. Confira se ha um navegador padrao definido.",
        _ => null
    };

    /// <summary>
    /// Revalidacao em segundo plano. Devolve o estado depois da tentativa.
    /// <para>
    /// Chamar isto com frequencia nao custa nada: se ainda nao passou o intervalo, sai
    /// sem tocar na rede.
    /// </para>
    /// </summary>
    public async Task<LicenseStatus> RefreshAsync(bool force = false, CancellationToken ct = default)
    {
        var guardada = store.Read();

        if (guardada is null)
        {
            return new LicenseStatus(LicenseState.NeedsActivation, null, null);
        }

        if (!force && DateTimeOffset.UtcNow - guardada.LastCheck < IntervaloDeRevalidacao)
        {
            return Check();
        }

        var resposta = await client.HeartbeatAsync(guardada.DeviceToken, MachineFingerprint.Current(), ct);

        if (resposta.IsTemporary)
        {
            // Problema nosso. O token em disco continua valendo pelo que resta dele.
            return Check();
        }

        return Guardar(guardada.DeviceToken, resposta);
    }

    /// <summary>
    /// Solta esta maquina. Chamado ao desinstalar ou quando o cliente troca de PC.
    /// <para>
    /// O arquivo local so e apagado se o servidor confirmar. Apagar antes deixaria a
    /// vaga presa no servidor e o cliente sem como soltar pelo app.
    /// </para>
    /// </summary>
    public async Task<bool> DeactivateAsync(CancellationToken ct = default)
    {
        var guardada = store.Read();

        if (guardada is null)
        {
            return true;
        }

        var resposta = await client.DeactivateAsync(guardada.DeviceToken, MachineFingerprint.Current(), ct);

        if (resposta.IsTemporary)
        {
            return false;
        }

        store.Clear();

        return true;
    }

    /// <summary>
    /// O nome e a foto de quem assinou.
    /// <para>
    /// Devolve <c>null</c> quando esta maquina ainda nao foi autorizada ou quando o
    /// servidor nao responde. Quem chama trata isso como "ainda nao sei" e mostra o
    /// que ja tinha - nunca como erro.
    /// </para>
    /// </summary>
    public async Task<AccountProfile?> ProfileAsync(CancellationToken ct = default)
    {
        var guardada = store.Read();

        return guardada is null
            ? null
            : await client.FetchProfileAsync(guardada.DeviceToken, MachineFingerprint.Current(), ct);
    }

    private LicenseStatus Guardar(string deviceToken, LicenseResponse resposta)
    {
        if (resposta is { Ok: true, Grant: { } concedido })
        {
            store.Write(new StoredLicense
            {
                DeviceToken = deviceToken,
                Token = concedido.Token,
                LastCheck = DateTimeOffset.UtcNow,
            });

            return Check();
        }

        if (resposta.IsTemporary)
        {
            return new LicenseStatus(
                LicenseState.NeedsInternet, null,
                "Nao conseguimos falar com o servidor agora. Tente de novo em alguns minutos.");
        }

        // Recusa de verdade: a licenca guardada nao serve mais para nada.
        if (resposta.Failure is LicenseFailure.Suspended
            or LicenseFailure.Expired
            or LicenseFailure.UnknownMachine)
        {
            store.Clear();
        }

        return new LicenseStatus(LicenseState.Refused, null, resposta.Message ?? Padrao(resposta.Failure));
    }

    private static string Padrao(LicenseFailure falha) => falha switch
    {
        LicenseFailure.NoLicense => "Sua conta ainda nao tem uma assinatura ativa.",
        LicenseFailure.AuthorizationFailed => "A autorizacao expirou ou ja foi usada. Tente de novo.",
        LicenseFailure.Suspended => "Esta licenca foi cancelada.",
        LicenseFailure.Expired => "Sua assinatura venceu.",
        LicenseFailure.NoSlots => "Esta licenca ja esta no limite de maquinas.",
        LicenseFailure.UnknownMachine => "Esta maquina nao esta mais na sua licenca.",
        _ => "Nao foi possivel validar a licenca agora."
    };
}
