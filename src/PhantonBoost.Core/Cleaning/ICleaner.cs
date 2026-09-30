namespace PhantonBoost.Core.Cleaning;

/// <summary>Quanto ha para apagar num alvo, sem apagar nada.</summary>
public sealed record CleanScan(long Bytes, int Files)
{
    public static readonly CleanScan Empty = new(0, 0);
}

/// <summary>O que foi apagado de fato.</summary>
/// <param name="Skipped">
/// Arquivos que estavam em uso ou sem permissao. Nao sao erro: um arquivo travado hoje
/// sai na proxima limpeza, e o usuario precisa saber que a conta nao fechou redonda.
/// </param>
public sealed record CleanResult(long BytesFreed, int FilesDeleted, int Skipped)
{
    public static readonly CleanResult Empty = new(0, 0, 0);
}

/// <summary>
/// Uma faxina. Diferente de <c>ITweak</c>, que promete simetria entre aplicar e reverter,
/// aqui <b>nao existe volta</b>: arquivo apagado nao volta de snapshot.
/// <para>
/// Por isso o contrato exige um <see cref="ScanAsync"/> separado do <see cref="CleanAsync"/>.
/// A tela mostra o que sera apagado antes de o usuario decidir, e essa e a unica protecao
/// que ele tem.
/// </para>
/// </summary>
public interface ICleaner
{
    string Id { get; }

    string Name { get; }

    /// <summary>O que sera apagado, em uma frase, sem eufemismo.</summary>
    string Description { get; }

    /// <summary>
    /// Custo real da limpeza, quando existe - lento na proxima abertura, engasgo ate o
    /// cache voltar a ser gerado. Nulo quando nao ha custo nenhum. O produto se vende por
    /// medir e nao mentir; esconder isso aqui seria vender o contrario.
    /// </summary>
    string? Warning { get; }

    Task<CleanScan> ScanAsync(CancellationToken ct = default);

    Task<CleanResult> CleanAsync(CancellationToken ct = default);
}
