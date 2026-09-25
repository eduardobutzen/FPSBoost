namespace PhantonBoost.App.Services;

/// <param name="Date">Data da novidade.</param>
/// <param name="Tag">Etiqueta curta. Ex.: "NOVO", "CORRECAO".</param>
/// <param name="Title">Titulo da entrada.</param>
/// <param name="Body">Texto, ja quebrado em linhas.</param>
public sealed record NewsItem(DateOnly Date, string Tag, string Title, string Body)
{
    public string DateLabel => Date.ToString("dd/MM/yyyy");
}

/// <summary>
/// Novidades exibidas no painel inicial.
/// <para>
/// Hoje o conteudo vem embutido no aplicativo. Quando houver servidor, e so trocar a fonte
/// desta classe por uma chamada de rede com cache local - o resto da tela nao muda. Ficar
/// buscando na internet antes de existir o que buscar so adicionaria uma falha possivel.
/// </para>
/// </summary>
public static class NewsFeed
{
    public static IReadOnlyList<NewsItem> Latest() =>
    [
        new(new DateOnly(2026, 9, 23), "NOVO",
            "Medicao de FPS antes e depois",
            "O painel agora mede FPS medio, 1% low e 0.1% low pelo tempo de cada quadro.\n"
            + "A medicao le eventos do proprio Windows, sem injetar nada no jogo, entao\n"
            + "convive com VAC, EAC e BattlEye sem risco."),

        new(new DateOnly(2026, 9, 23), "NOVO",
            "Otimizacoes separadas por jogo",
            "CS2, Fortnite e GTA V ganharam ajustes nos arquivos oficiais de configuracao.\n"
            + "Cada otimizacao mostra para qual jogo vale, e da para filtrar por titulo."),

        new(new DateOnly(2026, 9, 23), "NOVO",
            "Perfis de driver NVIDIA por jogo",
            "O painel ajusta o perfil que a propria NVIDIA distribui para cada jogo, usando\n"
            + "a mesma API do Painel de Controle da NVIDIA."),

        new(new DateOnly(2026, 9, 23), "SEGURANCA",
            "Tudo continua reversivel",
            "Antes de qualquer alteracao, o estado anterior vai para o disco. A aba Historico\n"
            + "desfaz item por item ou tudo de uma vez, mesmo depois de reiniciar o PC.")
    ];
}
