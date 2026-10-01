using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.Services;

/// <param name="Date">Data da novidade.</param>
/// <param name="Tag">Etiqueta curta. Ex.: "NOVO", "CORRECAO".</param>
/// <param name="Title">Titulo da entrada.</param>
/// <param name="Body">Texto, ja quebrado em linhas.</param>
public sealed record NewsItem(DateOnly Date, string Tag, string Title, string Body)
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
    public static async Task<IReadOnlyList<NewsItem>> LatestAsync(CancellationToken ct = default)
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

                return Embutidas();
            }

            var resposta = await bruta.Content.ReadFromJsonAsync<RespostaDeNovidades>(ct);
            var itens = (resposta?.Novidades ?? []).Select(Converter).ToList();

            return itens.Count > 0 ? itens : Embutidas();
        }
        catch (Exception ex)
        {
            AppLog.Info($"Novidades offline, usando a lista embutida: {ex.Message}");

            return Embutidas();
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

        var titulo = linhas.Length > 0 ? linhas[0] : $"Versao {versao.Versao}";
        var corpo = linhas.Length > 1 ? string.Join("\n", linhas.Skip(1)) : "";

        return new NewsItem(
            DateOnly.FromDateTime(versao.PublicadaEm.LocalDateTime),
            $"v{versao.Versao}",
            titulo,
            corpo);
    }

    /// <summary>A reserva de quem esta sem internet. Nao envelhece: fala do produto.</summary>
    internal static IReadOnlyList<NewsItem> Embutidas() =>
    [
        new(new DateOnly(2026, 9, 23), "MEDICAO",
            "O painel mede antes e depois",
            "FPS medio, 1% low e frametime pelo tempo de cada quadro.\n"
            + "A medicao le eventos do proprio Windows, sem injetar nada no jogo, entao\n"
            + "convive com VAC, EAC e BattlEye sem risco."),

        new(new DateOnly(2026, 9, 23), "JOGOS",
            "Otimizacoes separadas por jogo",
            "CS2, Fortnite e GTA V tem ajustes nos arquivos oficiais de configuracao.\n"
            + "Cada otimizacao mostra para qual jogo vale, e da para filtrar por titulo."),

        new(new DateOnly(2026, 9, 23), "SEGURANCA",
            "Tudo continua reversivel",
            "Antes de qualquer alteracao, o estado anterior vai para o disco. A aba Historico\n"
            + "desfaz item por item ou tudo de uma vez, mesmo depois de reiniciar o PC."),
    ];
}
