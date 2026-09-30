using Microsoft.Win32;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Startup;

/// <summary>De onde o Windows puxa o programa ao ligar.</summary>
public enum StartupSource
{
    /// <summary>Run do usuario atual.</summary>
    UserRegistry,

    /// <summary>Run da maquina, vale para todos os usuarios.</summary>
    MachineRegistry,

    /// <summary>Run de 32 bits da maquina, em WOW6432Node.</summary>
    MachineRegistry32,

    /// <summary>Pasta Inicializar do usuario.</summary>
    UserFolder,

    /// <summary>Pasta Inicializar de todos os usuarios.</summary>
    CommonFolder
}

/// <param name="Protected">
/// Item que o painel se recusa a desligar - protecao do Windows, por exemplo. Aparece na
/// lista, porque esconder daria a impressao de que nao existe, mas sem interruptor.
/// </param>
public sealed record StartupItem(
    string Name,
    string Command,
    StartupSource Source,
    bool IsEnabled,
    bool Protected,
    string? Note)
{
    public string SourceLabel => Source switch
    {
        StartupSource.UserRegistry => "Registro (seu usuario)",
        StartupSource.MachineRegistry => "Registro (todos os usuarios)",
        StartupSource.MachineRegistry32 => "Registro (32 bits)",
        StartupSource.UserFolder => "Pasta Inicializar",
        StartupSource.CommonFolder => "Pasta Inicializar (todos)",
        _ => "Desconhecido"
    };
}

/// <summary>
/// Le e liga/desliga os programas que sobem junto com o Windows.
/// <para>
/// Desligar aqui <b>nao apaga nada</b>: escreve em StartupApproved, exatamente o mesmo
/// lugar que o Gerenciador de Tarefas usa quando voce desativa um item por la. A entrada
/// original continua no registro, o Windows so passa a ignora-la - e religar e escrever
/// um byte de volta. Apagar a entrada renderia o mesmo efeito e seria irreversivel.
/// </para>
/// </summary>
public static class StartupInventory
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32Path = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";

    /// <summary>
    /// Primeiro byte do valor em StartupApproved: 2 significa ligado, 3 desligado. Foi
    /// conferido no registro desta maquina antes de virar codigo.
    /// </summary>
    private const byte Ligado = 0x02;

    private const byte Desligado = 0x03;

    /// <summary>
    /// Itens que o painel nunca oferece para desligar. Desativar a Protecao do Windows
    /// deixaria a maquina exposta, e nenhum FPS compensa isso.
    /// </summary>
    private static readonly Dictionary<string, string> Protegidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SecurityHealth"] = "Protecao do Windows. O painel nao desliga seguranca.",
        ["WindowsDefender"] = "Protecao do Windows. O painel nao desliga seguranca.",
        ["RTHDVCPL"] = "Painel de audio Realtek. Desligar costuma mudar o dispositivo de saida."
    };

    public static IReadOnlyList<StartupItem> Read()
    {
        List<StartupItem> itens = [];

        LerRegistro(itens, Registry.CurrentUser, RunPath, StartupSource.UserRegistry, "Run");
        LerRegistro(itens, Registry.LocalMachine, RunPath, StartupSource.MachineRegistry, "Run");
        LerRegistro(itens, Registry.LocalMachine, Run32Path, StartupSource.MachineRegistry32, "Run32");

        LerPasta(itens, Environment.SpecialFolder.Startup, StartupSource.UserFolder);
        LerPasta(itens, Environment.SpecialFolder.CommonStartup, StartupSource.CommonFolder);

        return [.. itens.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Liga ou desliga um item. Devolve false quando nao foi possivel escrever.</summary>
    public static bool SetEnabled(StartupItem item, bool enabled)
    {
        if (item.Protected)
        {
            return false;
        }

        var (raiz, sub) = Aprovacao(item.Source);

        try
        {
            using var chave = raiz.CreateSubKey($@"{ApprovedPath}\{sub}", writable: true);

            if (chave is null)
            {
                return false;
            }

            chave.SetValue(item.Name, ApprovalValue(enabled), RegistryValueKind.Binary);

            AppLog.Info($"Inicializacao: {item.Name} agora esta {(enabled ? "ligado" : "desligado")}.");

            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Nao foi possivel alterar a inicializacao de {item.Name}.", ex);
            return false;
        }
    }

    /// <summary>
    /// O valor de 12 bytes que o Windows espera em StartupApproved. Quando desligado, os
    /// oito bytes finais guardam o horario da mudanca; o Gerenciador de Tarefas mostra
    /// esse dado.
    /// <para>
    /// Publico porque e um contrato com o Windows, nao um detalhe nosso: o formato foi
    /// conferido no registro de uma maquina real e os testes o mantem assim.
    /// </para>
    /// </summary>
    public static byte[] ApprovalValue(bool enabled)
    {
        var dados = new byte[12];
        dados[0] = enabled ? Ligado : Desligado;

        if (!enabled)
        {
            BitConverter.TryWriteBytes(dados.AsSpan(4), DateTime.UtcNow.ToFileTimeUtc());
        }

        return dados;
    }

    private static void LerRegistro(
        List<StartupItem> destino,
        RegistryKey raiz,
        string caminho,
        StartupSource origem,
        string subAprovacao)
    {
        try
        {
            using var chave = raiz.OpenSubKey(caminho);

            if (chave is null)
            {
                return;
            }

            foreach (var nome in chave.GetValueNames())
            {
                var comando = chave.GetValue(nome)?.ToString() ?? string.Empty;

                destino.Add(Montar(nome, comando, origem, Habilitado(raiz, subAprovacao, nome)));
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Nao foi possivel ler {caminho}: {ex.Message}");
        }
    }

    private static void LerPasta(
        List<StartupItem> destino,
        Environment.SpecialFolder pasta,
        StartupSource origem)
    {
        var caminho = Environment.GetFolderPath(pasta);

        if (caminho.Length == 0 || !Directory.Exists(caminho))
        {
            return;
        }

        var raiz = origem == StartupSource.UserFolder ? Registry.CurrentUser : Registry.LocalMachine;

        try
        {
            foreach (var arquivo in Directory.EnumerateFiles(caminho).Where(f => !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
            {
                var nome = Path.GetFileName(arquivo);

                destino.Add(Montar(nome, arquivo, origem, Habilitado(raiz, "StartupFolder", nome)));
            }
        }
        catch (Exception ex)
        {
            AppLog.Debug($"Nao foi possivel ler a pasta de inicializacao: {ex.Message}");
        }
    }

    private static StartupItem Montar(string nome, string comando, StartupSource origem, bool ligado)
    {
        var chave = Path.GetFileNameWithoutExtension(nome);
        var protegido = Protegidos.TryGetValue(chave, out var motivo);

        return new StartupItem(nome, comando, origem, ligado, protegido, protegido ? motivo : null);
    }

    /// <summary>
    /// Ausente em StartupApproved significa ligado: o Windows so grava ali quando alguem
    /// mexe no item pela primeira vez.
    /// </summary>
    private static bool Habilitado(RegistryKey raiz, string sub, string nome)
    {
        try
        {
            using var chave = raiz.OpenSubKey($@"{ApprovedPath}\{sub}");

            return chave?.GetValue(nome) is not byte[] { Length: > 0 } dados || dados[0] != Desligado;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static (RegistryKey Raiz, string Sub) Aprovacao(StartupSource origem) => origem switch
    {
        StartupSource.UserRegistry => (Registry.CurrentUser, "Run"),
        StartupSource.MachineRegistry => (Registry.LocalMachine, "Run"),
        StartupSource.MachineRegistry32 => (Registry.LocalMachine, "Run32"),
        StartupSource.UserFolder => (Registry.CurrentUser, "StartupFolder"),
        _ => (Registry.LocalMachine, "StartupFolder")
    };
}
