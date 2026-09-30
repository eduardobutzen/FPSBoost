using PhantonBoost.Tweaks.Apps;
using Xunit;

namespace PhantonBoost.Tweaks.Tests;

/// <summary>
/// O catalogo de aplicativos removiveis e uma lista de permissao: o que nao esta nele
/// nunca aparece na tela de desinstalacao. Isso so protege enquanto a lista estiver
/// certa, e e disso que estes testes cuidam.
/// <para>
/// Perguntar ao proprio Windows "este pacote e removivel?" nao serve de filtro: numa
/// maquina real a resposta inclui a Microsoft Store, o Edge, os codecs de video e todos
/// os programas que o usuario instalou por conta propria.
/// </para>
/// </summary>
public sealed class RemovableAppsTests
{
    /// <summary>
    /// Pacotes que nunca podem entrar no catalogo. Tirar qualquer um deles quebraria a
    /// maquina de um jeito que o usuario nao conseguiria consertar sozinho - sem a Store,
    /// nem da para reinstalar o que foi removido.
    /// </summary>
    private static readonly string[] Proibidos =
    [
        "Microsoft.WindowsStore",
        "Microsoft.StorePurchaseApp",
        "Microsoft.DesktopAppInstaller",
        "Microsoft.MicrosoftEdge.Stable",
        "Microsoft.VCLibs",
        "Microsoft.NET.Native.Framework",
        "Microsoft.UI.Xaml",
        "Microsoft.WindowsAppRuntime",
        "NVIDIACorp.NVIDIAControlPanel",
        "Microsoft.SecHealthUI",
        "Microsoft.Windows.ShellExperienceHost",
        "Microsoft.Windows.StartMenuExperienceHost",
        "MicrosoftWindows.Client.CBS"
    ];

    /// <summary>
    /// Codecs. Sem eles o Windows para de abrir formatos comuns de video e imagem, e o
    /// sintoma - "meu video nao toca" - nao remete a uma limpeza feita semanas antes.
    /// </summary>
    private static readonly string[] Codecs =
    [
        "VideoExtension", "ImageExtension", "VideoExtensions", "WebMediaExtensions"
    ];

    [Fact]
    public void Nao_oferece_nenhum_pacote_critico()
    {
        var oferecidos = RemovableApps.All.Select(a => a.Package).ToList();

        foreach (var proibido in Proibidos)
        {
            Assert.DoesNotContain(oferecidos,
                p => p.StartsWith(proibido, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Nao_oferece_codecs_de_midia()
    {
        foreach (var app in RemovableApps.All)
        {
            Assert.DoesNotContain(Codecs,
                c => app.Package.Contains(c, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Nenhum_pacote_aparece_duas_vezes()
    {
        var repetidos = RemovableApps.All
            .GroupBy(a => a.Package, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(repetidos);
    }

    [Fact]
    public void Todo_item_se_explica_para_o_usuario()
    {
        foreach (var app in RemovableApps.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(app.Package), "Pacote sem identificador.");
            Assert.False(string.IsNullOrWhiteSpace(app.Name), $"{app.Package} sem nome legivel.");
            Assert.False(string.IsNullOrWhiteSpace(app.Description), $"{app.Package} sem descricao.");
        }
    }

    /// <summary>
    /// Componentes do Xbox tem uso real para quem joga: o login de varios jogos passa por
    /// eles. Podem ser removidos, mas nunca por um "marcar recomendados" de um clique.
    /// </summary>
    [Fact]
    public void Componentes_do_Xbox_nunca_entram_nos_recomendados()
    {
        var xbox = RemovableApps.All
            .Where(a => a.Package.Contains("Xbox", StringComparison.OrdinalIgnoreCase)
                        || a.Package.Contains("GamingApp", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(xbox);
        Assert.All(xbox, a => Assert.False(a.Recommended, $"{a.Package} nao pode ser recomendado."));
        Assert.All(xbox.Where(a => !a.Package.Contains("SpeechToText", StringComparison.OrdinalIgnoreCase)),
            a => Assert.NotNull(a.Warning));
    }

    [Fact]
    public void Todo_item_fora_dos_recomendados_explica_o_porque()
    {
        // Um item so sai da lista de recomendados quando tem contrapartida; se tem
        // contrapartida, ela precisa estar escrita.
        var semAviso = RemovableApps.All
            .Where(a => !a.Recommended && a.Warning is null)
            .Select(a => a.Package)
            .ToList();

        // Camera e legendas do Xbox nao quebram nada: so nao sao "bloat" para todo mundo.
        Assert.All(semAviso, p =>
            Assert.True(p is "Microsoft.WindowsCamera" or "Microsoft.XboxSpeechToTextOverlay",
                $"{p} esta fora dos recomendados mas nao diz por que."));
    }
}
