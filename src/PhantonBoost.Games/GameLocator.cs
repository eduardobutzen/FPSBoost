using System.Text.RegularExpressions;
using PhantonBoost.Core.Infrastructure;
using Microsoft.Win32;

namespace PhantonBoost.Games;

/// <summary>Uma conta da Steam nesta maquina. Um PC costuma ter mais de uma.</summary>
/// <param name="UserId">Pasta numerica em userdata.</param>
/// <param name="LocalConfigPath">Arquivo com as opcoes de inicializacao dos jogos.</param>
/// <param name="Cs2VideoConfigPath">Configuracao de video do CS2 desta conta, se existir.</param>
public sealed record SteamAccount(string UserId, string LocalConfigPath, string? Cs2VideoConfigPath);

/// <summary>
/// Descobre onde os jogos e suas configuracoes estao. Tudo aqui e somente leitura e tolera
/// ausencia: numa maquina sem Steam, sem Fortnite ou sem GTA, o painel simplesmente nao
/// oferece aquelas otimizacoes, em vez de quebrar.
/// </summary>
public static partial class GameLocator
{
    // ---------------- Steam / CS2 ----------------

    public static string? SteamPath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var path = key?.GetValue("SteamPath") as string;

            return string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Steam nao encontrada no registro: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Pasta do CS2. O jogo pode estar em qualquer biblioteca da Steam, inclusive em outro
    /// disco, entao o libraryfolders.vdf e consultado em vez de assumir a pasta padrao.
    /// </summary>
    public static string? Cs2InstallPath()
    {
        const string relative = @"steamapps\common\Counter-Strike Global Offensive";

        foreach (var library in SteamLibraries())
        {
            var candidate = Path.Combine(library, relative);

            if (Directory.Exists(Path.Combine(candidate, "game", "csgo")))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Pasta cfg do CS2, onde vive o autoexec.cfg.</summary>
    public static string? Cs2ConfigFolder()
    {
        var install = Cs2InstallPath();
        return install is null ? null : Path.Combine(install, "game", "csgo", "cfg");
    }

    public static IReadOnlyList<string> SteamLibraries()
    {
        var steam = SteamPath();
        if (steam is null)
        {
            return [];
        }

        var libraries = new List<string> { steam };
        var vdf = Path.Combine(steam, "config", "libraryfolders.vdf");

        if (!File.Exists(vdf))
        {
            return libraries;
        }

        try
        {
            foreach (Match match in LibraryPathPattern().Matches(File.ReadAllText(vdf)))
            {
                var path = match.Groups["path"].Value.Replace(@"\\", @"\");

                if (Directory.Exists(path) && !libraries.Contains(path, StringComparer.OrdinalIgnoreCase))
                {
                    libraries.Add(path);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"libraryfolders.vdf ilegivel: {ex.Message}");
        }

        return libraries;
    }

    /// <summary>
    /// Contas da Steam com dados locais. Uma maquina compartilhada tem varias, e aplicar a
    /// otimizacao em so uma delas deixaria o resultado dependendo de quem logou.
    /// </summary>
    public static IReadOnlyList<SteamAccount> SteamAccounts()
    {
        var steam = SteamPath();
        if (steam is null)
        {
            return [];
        }

        var root = Path.Combine(steam, "userdata");
        if (!Directory.Exists(root))
        {
            return [];
        }

        var accounts = new List<SteamAccount>();

        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            var id = Path.GetFileName(folder);
            var localConfig = Path.Combine(folder, "config", "localconfig.vdf");

            if (!File.Exists(localConfig))
            {
                continue;
            }

            var video = Path.Combine(folder, "730", "local", "cfg", "cs2_video.txt");

            accounts.Add(new SteamAccount(id, localConfig, File.Exists(video) ? video : null));
        }

        return accounts;
    }

    // ---------------- Fortnite ----------------

    /// <summary>Configuracao do Fortnite. E o unico arquivo que a Epic espera que seja editado.</summary>
    public static string FortniteSettingsPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FortniteGame", "Saved", "Config", "WindowsClient", "GameUserSettings.ini");

    public static bool IsFortnitePresent() => File.Exists(FortniteSettingsPath());

    // ---------------- GTA V ----------------

    /// <summary>
    /// GTA V guarda a configuracao em Documentos. Enhanced e Legacy usam pastas diferentes,
    /// e quem tem as duas versoes instaladas precisa das duas otimizadas.
    /// </summary>
    public static IReadOnlyList<string> GtaVSettingsPaths()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        return new[] { "GTA V Enhanced", "GTA V" }
            .Select(folder => Path.Combine(documents, "Rockstar Games", folder, "settings.xml"))
            .Where(File.Exists)
            .ToList();
    }

    public static bool IsGtaVPresent() => GtaVSettingsPaths().Count > 0;

    [GeneratedRegex(@"""path""\s*""(?<path>[^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex LibraryPathPattern();
}
