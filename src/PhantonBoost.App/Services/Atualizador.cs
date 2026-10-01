using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Core.Infrastructure;
using Velopack;
using Velopack.Sources;

namespace PhantonBoost.App.Services;

/// <summary>O que o servidor responde sobre a versao mais nova do canal.</summary>
internal sealed record RespostaDeVersao
{
    [JsonPropertyName("versao")]
    public string? Versao { get; init; }

    [JsonPropertyName("notas")]
    public string? Notas { get; init; }

    [JsonPropertyName("feed")]
    public string? Feed { get; init; }
}

/// <param name="Versao">A versao nova, como "1.2.0".</param>
/// <param name="Topicos">O que mudou, uma linha por mudanca.</param>
/// <param name="Info">O que o Velopack precisa para baixar.</param>
/// <param name="Feed">De onde baixar. Guardado para nao perguntar de novo ao aplicar.</param>
public sealed record AtualizacaoDisponivel(
    string Versao,
    IReadOnlyList<string> Topicos,
    UpdateInfo Info,
    string Feed);

/// <summary>
/// Procura e aplica versoes novas sem o cliente voltar ao site.
/// <para>
/// Sao dois servidores no caminho, e de proposito. Quem decide <b>se</b> ha
/// atualizacao e a nossa API, porque essa decisao tem regra de negocio: licenca
/// cancelada nao recebe versao nova, e as notas que aparecem na tela sao as que foram
/// escritas no painel de administracao. Quem <b>baixa e troca os arquivos</b> e o
/// Velopack, que ja e quem instalou o programa e sabe lidar com arquivo em uso, com
/// aplicar na saida e com voltar atras quando a troca falha.
/// </para>
/// <para>
/// Nada aqui interrompe quem esta usando o painel. Sem internet, sem licenca
/// autorizada ou com o feed fora do ar, a procura devolve <c>null</c> e o botao
/// simplesmente nao aparece - avisar "nao consegui procurar atualizacao" seria
/// transformar um nao-evento em preocupacao.
/// </para>
/// </summary>
public static class Atualizador
{
    /// <summary>
    /// Curto porque isto roda na abertura, junto de tudo mais. Procurar atualizacao
    /// nunca pode ser o motivo de o painel demorar a responder.
    /// </summary>
    private static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(8);

    /// <summary>A versao nova, se houver uma. Nunca lanca.</summary>
    public static async Task<AtualizacaoDisponivel?> ProcurarAsync(CancellationToken ct = default)
    {
        try
        {
            var token = Sessao.Licencas?.DeviceToken;

            if (string.IsNullOrEmpty(token))
            {
                // Maquina nao autorizada: quem chega aqui nem passou do portao de
                // licenca, entao nao ha instalacao nossa para atualizar.
                return null;
            }

            var (versao, topicos, feed) = await PerguntarAoSiteAsync(token, ct);

            if (versao is null)
            {
                return null;
            }

            // A comparacao fica aqui, e nao so no Velopack, porque quem manda e a
            // nossa API: ela ja filtrou licenca suspensa e canal.
            if (!EhMaisNova(versao))
            {
                return null;
            }

            var gerente = new UpdateManager(new SimpleWebSource(feed));

            if (!gerente.IsInstalled)
            {
                // Rodando da pasta de compilacao, ou copiado solto. Nao ha instalacao
                // para atualizar, e tentar faria o Velopack lancar.
                AppLog.Debug("Atualizacao: esta copia nao foi instalada, nada a fazer.");

                return null;
            }

            var info = await gerente.CheckForUpdatesAsync();

            if (info is null)
            {
                AppLog.Info(
                    $"O site anuncia a {versao}, mas o feed nao tem o pacote. "
                    + "A versao foi publicada sem --feed?");

                return null;
            }

            AppLog.Info($"Atualizacao disponivel: {info.TargetFullRelease.Version}.");

            return new AtualizacaoDisponivel(versao, topicos, info, feed);
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Procura por atualizacao falhou: {ex.Message}");

            return null;
        }
    }

    /// <summary>
    /// Baixa e reinicia no novo. Devolve a mensagem de erro, ou <c>null</c> quando deu
    /// certo - e nesse caso nem chega a voltar, porque o processo e substituido.
    /// </summary>
    /// <param name="progresso">0 a 100, para a barra da tela.</param>
    public static async Task<string?> AplicarAsync(
        AtualizacaoDisponivel atualizacao,
        Action<int> progresso,
        CancellationToken ct = default)
    {
        try
        {
            var gerente = new UpdateManager(new SimpleWebSource(atualizacao.Feed));

            await gerente.DownloadUpdatesAsync(atualizacao.Info, progresso, cancelToken: ct);

            AppLog.Info($"Pacote da {atualizacao.Versao} baixado. Reiniciando no novo.");

            /*
             * Reiniciar, e nao so sair: a pessoa clicou num botao dentro do programa e
             * espera continuar de onde parou. Daqui em diante quem manda e o Update.exe
             * - ele espera este processo morrer, troca os arquivos e abre a versao nova.
             */
            gerente.ApplyUpdatesAndRestart(atualizacao.Info);

            return null;
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao consegui aplicar a atualizacao.", ex);

            return ex.Message;
        }
    }

    private static async Task<(string? Versao, IReadOnlyList<string> Topicos, string Feed)>
        PerguntarAoSiteAsync(string token, CancellationToken ct)
    {
        var vazio = ((string?)null, (IReadOnlyList<string>)[], "");

        using var http = new HttpClient { Timeout = Paciencia };

        var endereco = new Uri(
            LicenseConfig.BaseAddress,
            $"api/v1/releases/latest?dispositivo={Uri.EscapeDataString(token)}");

        var bruta = await http.GetAsync(endereco, ct);

        // Mesma armadilha das novidades: rede de empresa e protecao contra excesso de
        // trafego respondem HTML, e tentar ler JSON disso da um erro que nao conta a
        // ninguem o que de fato aconteceu.
        var tipo = bruta.Content.Headers.ContentType?.MediaType;

        if (!bruta.IsSuccessStatusCode
            || tipo?.Contains("json", StringComparison.OrdinalIgnoreCase) != true)
        {
            AppLog.Debug(
                $"Atualizacao: o servidor respondeu {(int)bruta.StatusCode} como "
                + $"{tipo ?? "sem tipo"}.");

            return vazio;
        }

        var resposta = await bruta.Content.ReadFromJsonAsync<RespostaDeVersao>(ct);

        if (resposta?.Versao is not { Length: > 0 } versao
            || resposta.Feed is not { Length: > 0 } feed)
        {
            return vazio;
        }

        return (versao, Topicos(resposta.Notas, versao), feed);
    }

    /// <summary>As notas escritas no painel de administracao, uma linha por mudanca.</summary>
    private static IReadOnlyList<string> Topicos(string? notas, string versao)
    {
        var linhas = (notas ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimStart(' ', '-', '*', '•').Trim())
            .Where(l => l.Length > 0)
            .ToArray();

        return linhas.Length > 0 ? linhas : [$"Versao {versao} publicada."];
    }

    /// <summary>
    /// Compara a versao anunciada com a que esta rodando.
    /// <para>
    /// Separada e testavel porque e a regra que decide se o botao aparece, e errar
    /// para o lado de mais convida a pessoa a instalar o que ela ja tem.
    /// </para>
    /// </summary>
    internal static bool EhMaisNova(string anunciada, Version? atual = null)
    {
        atual ??= typeof(Atualizador).Assembly.GetName().Version ?? new Version(0, 0, 0);

        if (!Version.TryParse(anunciada, out var nova))
        {
            AppLog.Debug($"Atualizacao: nao entendi a versao '{anunciada}'.");

            return false;
        }

        /*
         * Normaliza antes de comparar. "1.2.0" tem tres partes e o Assembly sempre tem
         * quatro: sem isto, Version considera 1.2.0 menor que a 1.2.0.0 em execucao, e
         * nenhuma atualizacao apareceria - a falha silenciosa mais chata possivel,
         * porque tudo parece certo e o botao so nunca vem.
         */
        return Normal(nova) > Normal(atual);

        static Version Normal(Version v) =>
            new(v.Major, v.Minor, v.Build < 0 ? 0 : v.Build, v.Revision < 0 ? 0 : v.Revision);
    }
}
