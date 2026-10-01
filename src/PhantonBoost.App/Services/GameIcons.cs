using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.App.Services;

/// <param name="Label">Nome curto do jogo, usado como dica e como reserva.</param>
/// <param name="Icon">Logotipo, quando o arquivo existe. <c>null</c> cai para o texto.</param>
public sealed record GameBadge(string Label, BitmapImage? Icon)
{
    public bool HasIcon => Icon is not null;
}

/// <summary>
/// Logotipos dos jogos usados nas etiquetas das otimizacoes.
/// <para>
/// Os arquivos ficam em Assets/Games e sao incluidos por curinga no projeto, entao a
/// ausencia de um deles nao quebra a compilacao. Quando um logotipo nao esta presente,
/// a etiqueta daquele jogo volta a ser texto - a tela nunca fica com um buraco.
/// </para>
/// <para>
/// As marcas pertencem a Valve, Epic Games e Rockstar Games. Aqui identificam a qual
/// jogo cada otimizacao se aplica, que e uso descritivo, e nao sugerem vinculo.
/// </para>
/// </summary>
public static class GameIcons
{
    private static readonly Dictionary<GameTag, GameBadge> Cache = [];

    /// <summary>Extensoes procuradas, em ordem. Logotipo baixado vem em qualquer uma.</summary>
    private static readonly string[] Extensoes = [".png", ".jpg"];

    private static readonly (GameTag Tag, string Label, string Name)[] Known =
    [
        (GameTag.Cs2, "Counter-Strike 2", "cs2"),
        (GameTag.Fortnite, "Fortnite", "fortnite"),
        (GameTag.GtaV, "GTA V", "gtav")
    ];

    /// <summary>
    /// Etiquetas de uma otimizacao. Ajuste geral nao devolve nenhuma: o cabecalho do
    /// grupo ja diz que vale para todos os jogos, e repetir tres logotipos em cada linha
    /// so poluiria a lista.
    /// </summary>
    public static IReadOnlyList<GameBadge> For(GameTag games)
    {
        if (games == GameTag.General || games == GameTag.None)
        {
            return [];
        }

        return Known
            .Where(k => games.HasFlag(k.Tag))
            .Select(k => Get(k.Tag, k.Label, k.Name))
            .ToList();
    }

    private static GameBadge Get(GameTag tag, string label, string name)
    {
        if (Cache.TryGetValue(tag, out var cached))
        {
            return cached;
        }

        var icone = Extensoes.Select(ext => Load(name + ext)).FirstOrDefault(i => i is not null);
        var badge = new GameBadge(label, icone);
        Cache[tag] = badge;

        return badge;
    }

    /// <summary>
    /// Logotipo do proprio painel, quando o arquivo foi colocado em Assets/Brand.
    /// Sem ele, a trilha lateral mostra a inicial sobre a cor primaria.
    /// </summary>
    public static BitmapImage? Brand() =>
        Extensoes.Select(ext => Load("../Brand/logo" + ext)).FirstOrDefault(i => i is not null);

    /// <summary>
    /// O nome do assembly, perguntado ao proprio assembly.
    /// <para>
    /// Estava escrito a mao no endereco dos recursos. Quando o executavel foi
    /// renomeado de PhantonBoost para PhantomBoost, o endereco passou a apontar para
    /// um assembly que nao existe: <c>GetResourceStream</c> devolveu nulo, e a logo
    /// e os tres icones de jogo sumiram de uma vez - sem erro, sem log, so a letra
    /// de reserva no lugar. Perguntar em vez de repetir faz isso nao poder voltar.
    /// </para>
    /// </summary>
    private static readonly string Assembly =
        typeof(GameIcons).Assembly.GetName().Name
        ?? throw new InvalidOperationException("Assembly sem nome.");

    private static BitmapImage? Load(string file)
    {
        // Caminho qualificado pelo assembly. A forma curta resolveria contra o
        // executavel de entrada, o que funciona no painel mas quebra em qualquer
        // outro processo que carregue esta biblioteca - como um teste.
        var uri = new Uri($"pack://application:,,,/{Assembly};component/Assets/Games/{file}", UriKind.Absolute);

        try
        {
            // GetResourceStream devolve nulo quando o recurso nao foi compilado no
            // aplicativo, que e o caso enquanto o arquivo nao for colocado na pasta.
            if (Application.GetResourceStream(uri) is null)
            {
                return null;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.CacheOption = BitmapCacheOption.OnLoad;

            // Decodifica em 256 em vez do tamanho original. Sobra folga para tela de alta
            // densidade e evita guardar na memoria uma arte de mil pixels para desenhar
            // em algumas dezenas. A reducao final fica a cargo do modo de alta qualidade
            // declarado no XAML.
            image.DecodePixelWidth = 256;

            image.EndInit();
            image.Freeze();

            return image;
        }
        catch (IOException)
        {
            // Recurso ausente: a etiqueta cai para texto.
            return null;
        }
        catch (Exception ex)
        {
            AppLog.Warn($"Logotipo {file} nao pode ser carregado: {ex.Message}");
            return null;
        }
    }
}
