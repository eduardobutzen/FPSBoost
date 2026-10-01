using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.Services;

/// <param name="Date">Data da novidade.</param>
/// <param name="Tag">Etiqueta curta. Ex.: a versao.</param>
/// <param name="Topicos">
/// Uma linha por mudanca. Era titulo mais paragrafo, e virou lista: num cartao
/// estreito, texto corrido obriga a ler tudo para achar o que mudou - a lista deixa
/// correr o olho.
/// </param>
public sealed record NewsItem(DateOnly Date, string Tag, IReadOnlyList<string> Topicos)
{
    public string DateLabel => Date.ToString("dd/MM/yyyy");
}

/// <summary>Uma versao publicada, do jeito que o servidor manda.</summary>
internal sealed record Publicada
{
    [JsonPropertyName("versao")]
    public string Versao { get; init; } = "";

    [JsonPropertyName("notas")]
    public string? Notas { get; init; }

    [JsonPropertyName("publicadaEm")]
    public DateTimeOffset PublicadaEm { get; init; }
}

internal sealed record RespostaDeNovidades
{
    [JsonPropertyName("novidades")]
    public IReadOnlyList<Publicada> Novidades { get; init; } = [];
}

/// <summary>
/// Novidades exibidas no painel inicial.
/// <para>
/// Vem das versoes publicadas no site - as mesmas que o cliente ve na area dele.
/// Antes era uma lista escrita dentro do executavel, o que significava que publicar
/// uma versao nao aparecia para ninguem que ja tivesse instalado.
/// </para>
/// <para>
/// A lista embutida continua existindo como reserva, e nao por descuido: a tela
/// inicial nao pode ficar vazia porque a internet caiu. Quem esta offline ve o que o
/// programa sabe; quem esta online ve o que foi publicado.
/// </para>
/// </summary>
/// <param name="Itens">O que a tela desenha.</param>
/// <param name="DoServidor">
/// Falso quando a lista veio de dentro do programa. A tela diz isso em voz baixa:
/// sem esse sinal, "sem conexao" e "nada mudou" ficam identicos na tela, e foi
/// exatamente essa confusao que custou tres idas e voltas - o painel parecia
/// quebrado quando o problema era a rede.
/// </param>
public sealed record Novidades(IReadOnlyList<NewsItem> Itens, bool DoServidor);

public static class NewsFeed
{
    /// <summary>
    /// Curto porque isto e enfeite da tela inicial. Esperar dez segundos por
    /// novidades enquanto o resto do painel ja esta pronto seria trocar informacao
    /// util por uma tela que parece travada.
    /// </summary>
    private static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(6);

    /// <summary>
    /// O que o servidor publicou, ou a reserva quando nao da para perguntar.
    /// <para>
    /// Nunca lanca: a tela inicial abre de qualquer jeito.
    /// </para>
    /// </summary>
    public static async Task<Novidades> LatestAsync(CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = Paciencia };

            var bruta = await http.GetAsync(
                new Uri(LicenseConfig.BaseAddress, "api/v1/novidades"), ct);

            /*
             * Confere o tipo antes de tentar ler. Rede de empresa, portal de hotel e
             * protecao contra excesso de trafego respondem HTML com codigo de erro, e
             * "nao consegui ler o JSON" nao conta a ninguem o que de fato aconteceu.
             */
            var tipo = bruta.Content.Headers.ContentType?.MediaType;

            if (!bruta.IsSuccessStatusCode
                || tipo?.Contains("json", StringComparison.OrdinalIgnoreCase) != true)
            {
                AppLog.Info(
                    $"Novidades: o servidor respondeu {(int)bruta.StatusCode} como "
                    + $"{tipo ?? "sem tipo"}. Isso nao e resposta da nossa API - algo na "
                    + "rede respondeu no lugar dela.");

                return new Novidades(Embutidas(), false);
            }

            var resposta = await bruta.Content.ReadFromJsonAsync<RespostaDeNovidades>(ct);
            var itens = (resposta?.Novidades ?? []).Select(Converter).ToList();

            return itens.Count > 0 ? new Novidades(itens, true) : new Novidades(Embutidas(), false);
        }
        catch (Exception ex)
        {
            AppLog.Info($"Novidades offline, usando a lista embutida: {ex.Message}");

            return new Novidades(Embutidas(), false);
        }
    }

    /// <summary>
    /// Transforma uma versao publicada numa novidade.
    /// <para>
    /// A primeira linha das notas vira o titulo e o resto vira o corpo: e como quem
    /// publica ja escreve, uma mudanca por linha, e evita inventar um campo de titulo
    /// que o painel de administracao teria de pedir.
    /// </para>
    /// </summary>
    private static NewsItem Converter(Publicada versao)
    {
        var linhas = (versao.Notas ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimStart(' ', '-', '*', '•').Trim())
            .Where(l => l.Length > 0)
            .ToArray();

        return new NewsItem(
            DateOnly.FromDateTime(versao.PublicadaEm.LocalDateTime),
            $"v{versao.Versao}",
            linhas.Length > 0 ? linhas : [$"Versao {versao.Versao} publicada."]);
    }

    /// <summary>A reserva de quem esta sem internet. Nao envelhece: fala do produto.</summary>
    internal static IReadOnlyList<NewsItem> Embutidas() =>
    [
        new(new DateOnly(2026, 9, 23), "O PAINEL",
        [
            "Mede FPS medio, 1% low e frametime antes e depois.",
            "Le eventos do Windows, sem injetar nada no jogo.",
            "Convive com VAC, EAC e BattlEye.",
        ]),

        new(new DateOnly(2026, 9, 23), "JOGOS",
        [
            "CS2, Fortnite e GTA V tem perfil proprio.",
            "Cada otimizacao diz para qual jogo vale.",
            "Da para filtrar a lista por titulo.",
        ]),

        new(new DateOnly(2026, 9, 23), "SEGURANCA",
        [
            "O estado anterior vai para o disco antes de mudar.",
            "A aba Historico desfaz item por item.",
            "Funciona mesmo depois de reiniciar o PC.",
        ]),
    ];
}
