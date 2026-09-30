using PhantonBoost.Core.Cleaning;
using PhantonBoost.Games;

namespace PhantonBoost.Tweaks.Cleaning;

/// <summary>
/// As faxinas oferecidas na aba Debloat, na ordem em que aparecem.
/// <para>
/// Duas delas nao rendem FPS nenhum, e isso esta escrito no proprio item. O produto se
/// vende por medir e mostrar o resultado; oferecer limpeza de Prefetch como se fosse
/// ganho de desempenho seria vender exatamente o contrario.
/// </para>
/// </summary>
public static class CleanerCatalog
{
    public static IReadOnlyList<ICleaner> Build() =>
    [
        new PastasCleaner(
            "clean.temp",
            "Limpar cache do sistema",
            "Arquivos temporarios deixados pelo Windows e pelos programas instalados.",
            warning: null,
            Temporarios),

        new PastasCleaner(
            "clean.chrome",
            "Limpar temporarios do Chrome",
            "Cache de paginas, de codigo e da GPU. Nao toca em senhas, favoritos nem sessoes abertas.",
            "Feche o Chrome antes: com ele aberto quase tudo fica travado e a limpeza rende pouco.",
            CacheDoChrome),

        new PastasCleaner(
            "clean.games",
            "Limpar temporarios de jogos",
            "Cache de shaders da NVIDIA e do DirectX, cache da Steam e relatorios de falha dos jogos.",
            "Costuma ser o maior volume, mas os shaders sao recompilados do zero na proxima "
            + "partida: espere engasgos nos primeiros minutos de cada jogo.",
            TemporariosDeJogos),

        new PastasCleaner(
            "clean.recent",
            "Limpar historico de recentes",
            "Lista de arquivos recentes do Windows e os atalhos das jump lists da barra de tarefas.",
            "Nao muda desempenho. Serve para privacidade.",
            [Path.Combine(Ambiente("APPDATA"), @"Microsoft\Windows\Recent")]),

        new PastasCleaner(
            "clean.installers",
            "Limpar caches de instaladores e apps",
            "Pacotes que o Windows Update ja baixou e o cache de distribuicao entre maquinas.",
            "Uma atualizacao baixada e ainda nao instalada tera de ser baixada de novo.",
            CachesDeInstalacao),

        new PastasCleaner(
            "clean.prefetch",
            "Limpar Prefetch",
            "Os arquivos .pf que o Windows usa para prever o que carregar ao abrir um programa.",
            "Nao aumenta FPS, e por alguns dias deixa os programas abrindo mais devagar ate o "
            + "Windows refazer os arquivos. Esta aqui porque e pedido, nao porque ajuda.",
            [Path.Combine(Ambiente("WINDIR"), "Prefetch")],
            aceita: arquivo => arquivo.Extension.Equals(".pf", StringComparison.OrdinalIgnoreCase))
    ];

    private static IReadOnlyList<string> Temporarios =>
    [
        Path.GetTempPath(),
        Path.Combine(Ambiente("WINDIR"), "Temp")
    ];

    /// <summary>
    /// Cada perfil do Chrome tem cache propria. Varrer so o "Default" deixaria de fora
    /// quem usa mais de uma conta - caso comum de quem separa trabalho e jogo.
    /// </summary>
    private static IReadOnlyList<string> CacheDoChrome
    {
        get
        {
            var raiz = Path.Combine(Ambiente("LOCALAPPDATA"), @"Google\Chrome\User Data");

            if (!Directory.Exists(raiz))
            {
                return [];
            }

            string[] subpastas = ["Cache", "Code Cache", "GPUCache", @"Service Worker\CacheStorage"];

            IEnumerable<string> perfis;

            try
            {
                perfis = Directory.EnumerateDirectories(raiz)
                    .Where(d => Path.GetFileName(d) is "Default" or "System Profile"
                                || Path.GetFileName(d).StartsWith("Profile ", StringComparison.Ordinal));
            }
            catch (Exception)
            {
                return [];
            }

            return [.. perfis.SelectMany(p => subpastas.Select(s => Path.Combine(p, s)))];
        }
    }

    private static IReadOnlyList<string> TemporariosDeJogos
    {
        get
        {
            var local = Ambiente("LOCALAPPDATA");

            List<string> alvos =
            [
                // Shaders ja compilados. Na maquina de desenvolvimento esta pasta sozinha
                // passava de 4 GB - e o item mais pesado de toda a aba.
                Path.Combine(local, @"NVIDIA\DXCache"),
                Path.Combine(local, @"NVIDIA\GLCache"),
                Path.Combine(local, @"NVIDIA Corporation\NV_Cache"),
                Path.Combine(local, "D3DSCache"),

                // Relatorios de falha e logs, que so crescem.
                Path.Combine(local, @"FortniteGame\Saved\Logs"),
                Path.Combine(local, @"FortniteGame\Saved\Crashes"),
                Path.Combine(local, @"CrashDumps")
            ];

            if (GameLocator.SteamPath() is { } steam)
            {
                alvos.Add(Path.Combine(steam, @"steamapps\shadercache"));
                alvos.Add(Path.Combine(steam, @"appcache\httpcache"));
            }

            return alvos;
        }
    }

    /// <summary>
    /// De proposito <b>nao</b> inclui <c>Windows\Installer</c>: apesar de grande, e de
    /// onde o Windows tira os arquivos para reparar ou desinstalar programas. Limpar ali
    /// e o tipo de faxina que quebra desinstalacao meses depois, sem o usuario ligar uma
    /// coisa a outra.
    /// </summary>
    private static IReadOnlyList<string> CachesDeInstalacao =>
    [
        Path.Combine(Ambiente("WINDIR"), @"SoftwareDistribution\Download"),
        Path.Combine(Ambiente("WINDIR"), @"SoftwareDistribution\DeliveryOptimization")
    ];

    /// <summary>
    /// Variavel de ambiente que volta vazia geraria um caminho relativo apontando para
    /// sabe-se la onde. O <see cref="FolderCleaner"/> recusa alvo raso, mas e melhor o
    /// caminho nem chegar la.
    /// </summary>
    private static string Ambiente(string nome) =>
        Environment.GetEnvironmentVariable(nome) ?? string.Empty;

    private sealed class PastasCleaner(
        string id,
        string name,
        string description,
        string? warning,
        IReadOnlyList<string> roots,
        Func<FileInfo, bool>? aceita = null) : FolderCleaner
    {
        public override string Id { get; } = id;
        public override string Name { get; } = name;
        public override string Description { get; } = description;
        public override string? Warning { get; } = warning;

        protected override IEnumerable<string> Roots { get; } = roots;

        protected override bool Accepts(FileInfo file) => aceita?.Invoke(file) ?? true;
    }
}
