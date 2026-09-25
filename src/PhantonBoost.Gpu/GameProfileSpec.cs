using PhantonBoost.Core.Tweaks;
using NvAPIWrapper.DRS;

namespace PhantonBoost.Gpu;

/// <summary>
/// Uma configuracao de driver dentro de um perfil de jogo.
/// </summary>
/// <param name="Id">Identificador da configuracao no driver.</param>
/// <param name="Value">Valor desejado, no formato que a propria NVIDIA usa.</param>
/// <param name="Explanation">O que isso faz, em portugues, para aparecer na interface.</param>
public sealed record NvidiaSetting(KnownSettingId Id, uint Value, string Explanation);

/// <summary>
/// Perfil de driver de um jogo: o nome que aparece no Painel de Controle da NVIDIA,
/// os executaveis que ele cobre e as configuracoes aplicadas.
/// </summary>
public sealed record GameProfileSpec(
    string GameName,
    GameTag Tag,
    string ProfileName,
    IReadOnlyList<string> Executables,
    IReadOnlyList<NvidiaSetting> Settings);

/// <summary>
/// Perfis dos tres jogos do produto. As configuracoes nao sao iguais entre eles de proposito:
/// o que faz sentido num competitivo destroi a imagem de um jogo que as pessoas jogam
/// justamente para olhar.
/// </summary>
public static class GameProfiles
{
    /// <summary>Energia sempre no maximo: evita o driver rebaixar clock no meio da partida.</summary>
    private static NvidiaSetting MaxPerformance => new(
        KnownSettingId.PreferredPerformanceState,
        1, // PreferMaximum
        "Placa de video sempre em desempenho maximo, sem rebaixar clock durante a partida");

    /// <summary>
    /// Uma unica imagem na fila da CPU. E o que a NVIDIA chama de Low Latency Mode "On".
    /// O modo "Ultra" do Painel de Controle nao e exposto na API publica do driver, entao o
    /// painel nao promete Ultra - promete o que consegue entregar de verdade.
    /// </summary>
    private static NvidiaSetting LowLatency => new(
        KnownSettingId.PreRenderLimit,
        1,
        "No maximo uma imagem na fila entre o seu clique e a tela");

    /// <summary>Cache de shader em disco: corta a travadinha de compilacao.</summary>
    private static NvidiaSetting ShaderCache => new(
        KnownSettingId.PerformanceStateShaderDiskCache,
        1, // On
        "Cache de shader em disco ligado, para reduzir travadinhas de compilacao");

    private static NvidiaSetting VSyncOff => new(
        KnownSettingId.VSyncMode,
        138504007, // ForceOff
        "Sincronizacao vertical desligada, que e o que tira atraso de entrada");

    private static NvidiaSetting PerformanceFiltering => new(
        KnownSettingId.QualityEnhancements,
        20, // HighPerformance
        "Filtragem de textura priorizando desempenho em vez de nitidez");

    public static GameProfileSpec Cs2 { get; } = new(
        GameName: "Counter-Strike 2",
        Tag: GameTag.Cs2,
        ProfileName: "PhantonBoost - Counter-Strike 2",
        Executables: ["cs2.exe"],
        Settings: [MaxPerformance, LowLatency, VSyncOff, PerformanceFiltering, ShaderCache]);

    public static GameProfileSpec Fortnite { get; } = new(
        GameName: "Fortnite",
        Tag: GameTag.Fortnite,
        ProfileName: "PhantonBoost - Fortnite",
        Executables: ["FortniteClient-Win64-Shipping.exe"],
        Settings: [MaxPerformance, LowLatency, VSyncOff, PerformanceFiltering, ShaderCache]);

    /// <summary>
    /// GTA V fica de fora da filtragem por desempenho e do VSync forcado: e um jogo que as
    /// pessoas jogam para olhar, e muita gente usa G-Sync nele. Aqui so entra o que ajuda
    /// sem estragar a imagem.
    /// <para>
    /// Os dois executaveis tem perfis distintos no driver (Enhanced e Legacy) e ambos sao
    /// configurados, porque o jogador pode ter qualquer uma das versoes.
    /// </para>
    /// </summary>
    public static GameProfileSpec GtaV { get; } = new(
        GameName: "GTA V",
        Tag: GameTag.GtaV,
        ProfileName: "PhantonBoost - Grand Theft Auto V",
        Executables: ["GTA5_Enhanced.exe", "GTA5.exe"],
        Settings: [MaxPerformance, LowLatency, ShaderCache]);

    public static IReadOnlyList<GameProfileSpec> All { get; } = [Cs2, Fortnite, GtaV];
}
