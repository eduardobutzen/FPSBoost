namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// Tipo de recurso do sistema que foi alterado. Cada tipo tem um restaurador
/// generico, o que permite reverter um snapshot antigo mesmo que a otimizacao
/// que o criou nao exista mais na versao atual do app.
/// </summary>
public enum RestoreKind
{
    RegistryValue,
    Service,
    File,
    PowerPlan,
    DisplayMode,
    NvidiaProfileSetting
}

/// <summary>
/// Um unico valor do sistema no estado em que estava ANTES da otimizacao ser aplicada.
/// E a unidade atomica de rollback.
/// </summary>
/// <param name="Kind">Que tipo de recurso foi alterado.</param>
/// <param name="Target">Identificador do recurso. Ex.: "HKLM\SYSTEM\...\GraphicsDrivers|HwSchMode".</param>
/// <param name="PreviousValue">Valor anterior serializado como texto. <c>null</c> = o valor nao existia.</param>
/// <param name="ValueType">Tipo do valor, quando relevante. Ex.: "DWord", "String", "Automatic".</param>
/// <param name="BackupPath">Caminho da copia de seguranca, para <see cref="RestoreKind.File"/>.</param>
public sealed record RestoreEntry(
    RestoreKind Kind,
    string Target,
    string? PreviousValue,
    string? ValueType = null,
    string? BackupPath = null)
{
    /// <summary><c>true</c> quando o valor nao existia antes e a reversao deve apaga-lo.</summary>
    public bool DidNotExist => PreviousValue is null && BackupPath is null;
}
