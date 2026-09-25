using Microsoft.Win32;

namespace PhantonBoost.Core.Actions;

/// <summary>
/// Um valor de registro que uma otimizacao quer deixar em determinado estado.
/// </summary>
/// <param name="Hive">HKLM ou HKCU. O painel roda elevado, entao HKLM e gravavel.</param>
/// <param name="SubKey">Caminho da chave, sem o hive. Criada se nao existir.</param>
/// <param name="Name">Nome do valor.</param>
/// <param name="DesiredValue">Valor a escrever.</param>
/// <param name="Kind">Tipo do valor no registro.</param>
public sealed record RegistryValueSpec(
    RegistryHive Hive,
    string SubKey,
    string Name,
    object DesiredValue,
    RegistryValueKind Kind)
{
    public static RegistryValueSpec Dword(RegistryHive hive, string subKey, string name, int value) =>
        new(hive, subKey, name, value, RegistryValueKind.DWord);

    public static RegistryValueSpec Text(RegistryHive hive, string subKey, string name, string value) =>
        new(hive, subKey, name, value, RegistryValueKind.String);

    /// <summary>
    /// Identificador usado no snapshot. Precisa ser estavel entre versoes do app,
    /// porque e por ele que a reversao reencontra o valor anos depois.
    /// </summary>
    public string Target => $"{HivePrefix}\\{SubKey}|{Name}";

    public string HivePrefix => Hive switch
    {
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.CurrentUser => "HKCU",
        RegistryHive.ClassesRoot => "HKCR",
        RegistryHive.Users => "HKU",
        _ => Hive.ToString()
    };
}
