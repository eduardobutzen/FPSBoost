using System.Diagnostics;
using PhantonBoost.Core.Cleaning;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// A limpeza e a unica parte do painel que nao tem volta: arquivo apagado nao volta de
/// snapshot. Estes testes cobrem exatamente as regras que impedem o app de apagar o que
/// o usuario nao pediu.
/// <para>
/// Tudo acontece numa pasta descartavel criada para cada teste. Nenhum caminho real da
/// maquina e usado em lugar nenhum daqui.
/// </para>
/// </summary>
public sealed class FolderCleanerTests : IDisposable
{
    private readonly string _raiz = Path.Combine(
        Path.GetTempPath(), "phantonboost-limpeza", Guid.NewGuid().ToString("N"));

    public FolderCleanerTests() => Directory.CreateDirectory(_raiz);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_raiz, recursive: true);
        }
        catch (Exception)
        {
            // Pasta de teste travada nao pode derrubar a suite.
        }
    }

    [Fact]
    public async Task Apaga_o_conteudo_e_preserva_a_pasta_raiz()
    {
        var alvo = Pasta("cache");
        Arquivo(alvo, "a.tmp", 1000);
        Arquivo(alvo, "b.tmp", 2000);
        Envelhecer(alvo);

        var resultado = await new Faxina(alvo).CleanAsync();

        Assert.Equal(2, resultado.FilesDeleted);
        Assert.Equal(3000, resultado.BytesFreed);
        Assert.True(Directory.Exists(alvo), "A pasta alvo nunca pode ser removida.");
        Assert.Empty(Directory.GetFiles(alvo));
    }

    [Fact]
    public async Task Scan_mede_sem_apagar_nada()
    {
        var alvo = Pasta("cache");
        Arquivo(alvo, "a.tmp", 4096);
        Envelhecer(alvo);

        var scan = await new Faxina(alvo).ScanAsync();

        Assert.Equal(1, scan.Files);
        Assert.Equal(4096, scan.Bytes);
        Assert.True(File.Exists(Path.Combine(alvo, "a.tmp")), "Scan nao pode apagar.");
    }

    [Fact]
    public async Task Poupa_arquivo_recem_escrito_porque_provavelmente_esta_em_uso()
    {
        var alvo = Pasta("cache");

        var velho = Arquivo(alvo, "velho.tmp", 100);
        File.SetLastWriteTimeUtc(velho, DateTime.UtcNow.AddHours(-1));

        // Recem escrito: um instalador rodando agora poderia estar no meio da gravacao.
        Arquivo(alvo, "novo.tmp", 100);

        var resultado = await new Faxina(alvo).CleanAsync();

        Assert.Equal(1, resultado.FilesDeleted);
        Assert.False(File.Exists(velho));
        Assert.True(File.Exists(Path.Combine(alvo, "novo.tmp")));
    }

    [SkippableFact]
    public async Task Nao_atravessa_junction_para_fora_do_alvo()
    {
        var alvo = Pasta("cache");
        var fora = Pasta("intocavel");
        var precioso = Arquivo(fora, "documento.txt", 500);
        Envelhecer(fora);

        Skip.IfNot(CriarJunction(Path.Combine(alvo, "atalho"), fora),
            "Nao foi possivel criar a junction neste ambiente.");

        var resultado = await new Faxina(alvo).CleanAsync();

        Assert.True(File.Exists(precioso),
            "Seguir a junction faria o app apagar arquivo fora da pasta que ele anunciou.");
        Assert.Equal(0, resultado.FilesDeleted);
    }

    [Fact]
    public async Task Recusa_pasta_de_sistema_como_alvo()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        var scan = await new Faxina(windows).ScanAsync();
        var resultado = await new Faxina(windows).CleanAsync();

        Assert.Equal(0, scan.Files);
        Assert.Equal(0, resultado.FilesDeleted);
    }

    [Fact]
    public async Task Recusa_alvo_raso_demais()
    {
        // O caso real: variavel de ambiente vazia faz o caminho montado virar a raiz.
        var raizDoDisco = Path.GetPathRoot(Environment.SystemDirectory)!;

        var resultado = await new Faxina(raizDoDisco).CleanAsync();

        Assert.Equal(0, resultado.FilesDeleted);
    }

    [Fact]
    public async Task Arquivo_travado_conta_como_pulado_e_nao_derruba_a_limpeza()
    {
        var alvo = Pasta("cache");
        Arquivo(alvo, "livre.tmp", 100);
        var travado = Arquivo(alvo, "travado.tmp", 100);
        Envelhecer(alvo);

        using (new FileStream(travado, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var resultado = await new Faxina(alvo).CleanAsync();

            Assert.Equal(1, resultado.FilesDeleted);
            Assert.Equal(1, resultado.Skipped);
        }

        Assert.True(File.Exists(travado));
    }

    [Fact]
    public async Task Remove_subpastas_que_ficaram_vazias_mas_mantem_a_raiz()
    {
        var alvo = Pasta("cache");
        var funda = Path.Combine(alvo, "a", "b", "c");
        Directory.CreateDirectory(funda);
        Arquivo(funda, "x.tmp", 10);
        Envelhecer(alvo);

        await new Faxina(alvo).CleanAsync();

        Assert.True(Directory.Exists(alvo));
        Assert.False(Directory.Exists(Path.Combine(alvo, "a")),
            "Subpasta que ficou vazia deveria sair junto.");
    }

    [Fact]
    public async Task Respeita_o_filtro_por_extensao()
    {
        var alvo = Pasta("prefetch");
        Arquivo(alvo, "app.pf", 100);
        Arquivo(alvo, "layout.ini", 100);
        Envelhecer(alvo);

        var faxina = new Faxina(alvo) { SomenteExtensao = ".pf" };
        var resultado = await faxina.CleanAsync();

        Assert.Equal(1, resultado.FilesDeleted);
        Assert.True(File.Exists(Path.Combine(alvo, "layout.ini")));
    }

    [Fact]
    public async Task Pasta_inexistente_nao_e_erro()
    {
        var resultado = await new Faxina(Path.Combine(_raiz, "nunca-existiu")).CleanAsync();

        Assert.Equal(CleanResult.Empty, resultado);
    }

    // ----------------------------------------------------------------------

    private string Pasta(string nome)
    {
        var caminho = Path.Combine(_raiz, nome);
        Directory.CreateDirectory(caminho);

        return caminho;
    }

    private static string Arquivo(string pasta, string nome, int bytes)
    {
        var caminho = Path.Combine(pasta, nome);
        File.WriteAllBytes(caminho, new byte[bytes]);

        return caminho;
    }

    /// <summary>
    /// Empurra a data de escrita para tras, senao a regra de idade minima poupa os
    /// arquivos que o proprio teste acabou de criar.
    /// </summary>
    private static void Envelhecer(string pasta)
    {
        foreach (var arquivo in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(arquivo, DateTime.UtcNow.AddHours(-1));
        }
    }

    private static bool CriarJunction(string link, string destino)
    {
        try
        {
            using var processo = Process.Start(new ProcessStartInfo("cmd.exe",
                $"/c mklink /J \"{link}\" \"{destino}\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });

            processo!.WaitForExit(10_000);

            return processo.ExitCode == 0 && Directory.Exists(link);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private sealed class Faxina(string raiz) : FolderCleaner
    {
        public string? SomenteExtensao { get; init; }

        public override string Id => "teste";
        public override string Name => "Faxina de teste";
        public override string Description => "Existe so nos testes.";

        protected override IEnumerable<string> Roots { get; } = [raiz];

        protected override bool Accepts(FileInfo file) =>
            SomenteExtensao is null
            || file.Extension.Equals(SomenteExtensao, StringComparison.OrdinalIgnoreCase);
    }
}
