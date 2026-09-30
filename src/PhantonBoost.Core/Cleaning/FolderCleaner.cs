using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Cleaning;

/// <summary>
/// Apaga o <b>conteudo</b> de um conjunto de pastas. A pasta em si nunca e removida:
/// varios programas assumem que ela existe e quebram se ela sumir.
/// <para>
/// Todas as regras de seguranca moram aqui, e nao em cada faxina, porque errar uma vez
/// significa apagar arquivo do usuario que nao volta.
/// </para>
/// </summary>
public abstract class FolderCleaner : ICleaner
{
    /// <summary>
    /// Arquivo mexido agora provavelmente esta em uso por um instalador ou pelo proprio
    /// jogo aberto. Apagar no meio da escrita quebra o programa que estava usando.
    /// </summary>
    private static readonly TimeSpan IdadeMinima = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Pastas que nunca podem ser alvo, por mais que um caminho mal montado aponte para
    /// elas. Ultima linha de defesa contra variavel de ambiente vazia: se %TEMP% vier em
    /// branco, o caminho montado acaba virando a raiz do disco.
    /// </summary>
    private static readonly string[] Proibidas =
    [
        Pasta(Environment.SpecialFolder.Windows),
        Pasta(Environment.SpecialFolder.System),
        Pasta(Environment.SpecialFolder.SystemX86),
        Pasta(Environment.SpecialFolder.ProgramFiles),
        Pasta(Environment.SpecialFolder.ProgramFilesX86),
        Pasta(Environment.SpecialFolder.UserProfile),
        Pasta(Environment.SpecialFolder.LocalApplicationData),
        Pasta(Environment.SpecialFolder.ApplicationData),
        Pasta(Environment.SpecialFolder.CommonApplicationData),
        Pasta(Environment.SpecialFolder.MyDocuments)
    ];

    public abstract string Id { get; }

    public abstract string Name { get; }

    public abstract string Description { get; }

    public virtual string? Warning => null;

    /// <summary>Pastas cujo conteudo sera apagado.</summary>
    protected abstract IEnumerable<string> Roots { get; }

    /// <summary>
    /// Filtro por arquivo. Por padrao aceita tudo; faxinas que so devem tocar em certas
    /// extensoes sobrescrevem.
    /// </summary>
    protected virtual bool Accepts(FileInfo file) => true;

    public Task<CleanScan> ScanAsync(CancellationToken ct = default) =>
        Task.Run(() =>
        {
            long bytes = 0;
            var contagem = 0;

            foreach (var arquivo in Candidatos(ct))
            {
                bytes += arquivo.Length;
                contagem++;
            }

            return new CleanScan(bytes, contagem);
        }, ct);

    public Task<CleanResult> CleanAsync(CancellationToken ct = default) =>
        Task.Run(() =>
        {
            long liberados = 0;
            var apagados = 0;
            var pulados = 0;

            foreach (var arquivo in Candidatos(ct))
            {
                // O tamanho tem de ser lido antes do Delete: depois o FileInfo nao
                // responde mais.
                var tamanho = arquivo.Length;

                try
                {
                    // Somente leitura e comum em cache de jogo e faria o Delete lancar.
                    if (arquivo.IsReadOnly)
                    {
                        arquivo.IsReadOnly = false;
                    }

                    arquivo.Delete();

                    liberados += tamanho;
                    apagados++;
                }
                catch (Exception)
                {
                    // Arquivo travado por processo aberto. Esperado, nao e falha: entra
                    // na conta de pulados e sai na proxima limpeza.
                    pulados++;
                }
            }

            RemoverPastasVazias(ct);

            return new CleanResult(liberados, apagados, pulados);
        }, ct);

    private IEnumerable<FileInfo> Candidatos(CancellationToken ct)
    {
        var corte = DateTime.UtcNow - IdadeMinima;

        foreach (var raiz in Roots.Where(Segura))
        {
            foreach (var arquivo in Percorrer(raiz, ct))
            {
                if (arquivo.LastWriteTimeUtc <= corte && Accepts(arquivo))
                {
                    yield return arquivo;
                }
            }
        }
    }

    /// <summary>
    /// Caminhada manual em vez de <c>SearchOption.AllDirectories</c>, por dois motivos:
    /// uma pasta sem permissao no meio derruba a enumeracao inteira, e o metodo pronto
    /// atravessa junctions - seguir uma levaria a apagar arquivo fora do alvo.
    /// </summary>
    private static IEnumerable<FileInfo> Percorrer(string raiz, CancellationToken ct)
    {
        var pilha = new Stack<DirectoryInfo>();
        pilha.Push(new DirectoryInfo(raiz));

        while (pilha.Count > 0)
        {
            ct.ThrowIfCancellationRequested();

            var pasta = pilha.Pop();
            FileInfo[] arquivos;
            DirectoryInfo[] subpastas;

            try
            {
                arquivos = pasta.GetFiles();
                subpastas = pasta.GetDirectories();
            }
            catch (Exception)
            {
                // Sem permissao, ou a pasta sumiu no caminho: ignora o ramo e segue.
                continue;
            }

            foreach (var arquivo in arquivos)
            {
                yield return arquivo;
            }

            foreach (var sub in subpastas.Where(s => !s.Attributes.HasFlag(FileAttributes.ReparsePoint)))
            {
                pilha.Push(sub);
            }
        }
    }

    /// <summary>
    /// Tira as subpastas que ficaram vazias. A raiz fica sempre: programas contam com ela
    /// existindo.
    /// </summary>
    private void RemoverPastasVazias(CancellationToken ct)
    {
        foreach (var raiz in Roots.Where(Segura))
        {
            var encontradas = new List<DirectoryInfo>();
            var pilha = new Stack<DirectoryInfo>();
            pilha.Push(new DirectoryInfo(raiz));

            while (pilha.Count > 0)
            {
                ct.ThrowIfCancellationRequested();

                DirectoryInfo[] subpastas;

                try
                {
                    subpastas = pilha.Pop().GetDirectories();
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (var sub in subpastas.Where(s => !s.Attributes.HasFlag(FileAttributes.ReparsePoint)))
                {
                    encontradas.Add(sub);
                    pilha.Push(sub);
                }
            }

            // Da mais funda para a mais rasa: so nessa ordem uma pasta que continha
            // apenas pastas vazias tambem fica vazia a tempo de ser removida.
            foreach (var pasta in encontradas.OrderByDescending(p => p.FullName.Length))
            {
                try
                {
                    if (pasta.Exists && pasta.GetFileSystemInfos().Length == 0)
                    {
                        pasta.Delete();
                    }
                }
                catch (Exception)
                {
                    // Mesma historia dos arquivos travados: nao e falha.
                }
            }
        }
    }

    /// <summary>
    /// Um alvo so vale se existir, estiver pelo menos dois niveis abaixo da raiz do disco
    /// e nao for pasta de sistema.
    /// </summary>
    private static bool Segura(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
        {
            return false;
        }

        string cheio;

        try
        {
            cheio = Path.TrimEndingDirectorySeparator(Path.GetFullPath(caminho));
        }
        catch (Exception)
        {
            return false;
        }

        if (!Directory.Exists(cheio))
        {
            return false;
        }

        // A raiz do disco tem 1 parte; a pasta do Windows tem 2. Nenhuma pode ser alvo.
        if (cheio.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries).Length < 3)
        {
            AppLog.Error($"Alvo de limpeza raso demais, recusado: {cheio}");
            return false;
        }

        if (Proibidas.Any(p => p.Length > 0 && string.Equals(cheio, p, StringComparison.OrdinalIgnoreCase)))
        {
            AppLog.Error($"Alvo de limpeza e pasta de sistema, recusado: {cheio}");
            return false;
        }

        return true;
    }

    private static string Pasta(Environment.SpecialFolder pasta)
    {
        var caminho = Environment.GetFolderPath(pasta);

        return caminho.Length == 0 ? string.Empty : Path.TrimEndingDirectorySeparator(caminho);
    }
}
