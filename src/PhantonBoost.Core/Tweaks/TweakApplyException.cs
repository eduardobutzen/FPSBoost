namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Falha no meio da aplicacao de uma otimizacao. Carrega as entradas de reversao ja
/// capturadas ate o ponto da falha: sem isso, uma otimizacao que escreve tres valores e
/// quebra no segundo deixaria o sistema alterado e sem caminho de volta.
/// </summary>
public sealed class TweakApplyException(
    string message,
    IReadOnlyList<RestoreEntry> partialEntries,
    Exception? inner = null)
    : Exception(message, inner)
{
    public IReadOnlyList<RestoreEntry> PartialEntries { get; } = partialEntries;
}
