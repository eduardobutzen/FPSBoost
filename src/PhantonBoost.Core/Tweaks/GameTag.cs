namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Para quais jogos uma otimizacao vale. Existe porque o catalogo mistura dois tipos
/// bem diferentes de coisa: ajuste do Windows, que ajuda em tudo que o PC roda, e ajuste
/// do proprio jogo, que so faz sentido para quem joga aquele titulo. Sem essa distincao
/// visivel, o usuario nao sabe o que esta ligando.
/// </summary>
[Flags]
public enum GameTag
{
    None = 0,
    Cs2 = 1,
    Fortnite = 2,
    GtaV = 4,

    /// <summary>Otimizacao geral do sistema: vale para os tres jogos e para o resto do PC.</summary>
    General = Cs2 | Fortnite | GtaV
}

public static class GameTagExtensions
{
    /// <summary>Etiquetas curtas para a interface. Geral vira uma etiqueta so.</summary>
    public static IReadOnlyList<string> ToLabels(this GameTag tag)
    {
        if (tag == GameTag.None)
        {
            return [];
        }

        if (tag == GameTag.General)
        {
            return ["GERAL"];
        }

        var labels = new List<string>(3);

        if (tag.HasFlag(GameTag.Cs2)) { labels.Add("CS2"); }
        if (tag.HasFlag(GameTag.Fortnite)) { labels.Add("FORTNITE"); }
        if (tag.HasFlag(GameTag.GtaV)) { labels.Add("GTA V"); }

        return labels;
    }

    /// <summary>Se a otimizacao deve aparecer quando o usuario filtra por um jogo.</summary>
    public static bool Matches(this GameTag tag, GameTag filter) =>
        filter == GameTag.General || (tag & filter) != 0;
}
