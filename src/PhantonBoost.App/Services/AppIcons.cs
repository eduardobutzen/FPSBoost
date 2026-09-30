using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using PhantonBoost.Core.Apps;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.Services;

/// <summary>
/// Icone de um aplicativo da Store, tirado da propria pasta do pacote.
/// <para>
/// O caminho que o manifesto declara - <c>Assets\AppList.png</c>, por exemplo - <b>nao
/// existe em disco</b>. Foi conferido nesta maquina: o Windows guarda apenas variantes
/// com sufixo (<c>.scale-200</c>, <c>.targetsize-48_altform-unplated</c>), e cabe a quem
/// le escolher qual serve. Tentar abrir o caminho literal falha em todo pacote.
/// </para>
/// </summary>
public static class AppIcons
{
    /// <summary>
    /// Ordem de preferencia dos sufixos.
    /// <para>
    /// "unplated" vem primeiro porque e a arte sem a placa de fundo quadrada, feita para
    /// aparecer sobre fundo escuro - que e o caso aqui. "lightunplated" e a mesma ideia
    /// para tema claro e ficaria quase invisivel no painel, entao fica de fora.
    /// </para>
    /// </summary>
    private static readonly string[] Preferidos =
    [
        "targetsize-48_altform-unplated",
        "targetsize-64_altform-unplated",
        "targetsize-32_altform-unplated",
        "targetsize-256_altform-unplated",
        "scale-200",
        "targetsize-48",
        "targetsize-64",
        "scale-100"
    ];

    private const int LarguraDecodificada = 64;

    public static ImageSource? Resolve(InstalledApp app)
    {
        if (string.IsNullOrWhiteSpace(app.InstallLocation) || !Directory.Exists(app.InstallLocation))
        {
            return null;
        }

        try
        {
            var relativo = CaminhoDoManifesto(app.InstallLocation);

            if (relativo is null)
            {
                return null;
            }

            var arquivo = MelhorVariante(Path.Combine(app.InstallLocation, relativo));

            return arquivo is null ? null : Carregar(arquivo);
        }
        catch (Exception ex)
        {
            // Icone e enfeite: nenhuma falha aqui pode impedir a lista de aparecer.
            AppLog.Debug($"Sem icone para {app.Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Le o logo declarado no AppxManifest. Procura por nome local para nao depender dos
    /// prefixos de namespace, que variam de pacote para pacote.
    /// </summary>
    private static string? CaminhoDoManifesto(string pasta)
    {
        var manifesto = Path.Combine(pasta, "AppxManifest.xml");

        if (!File.Exists(manifesto))
        {
            return null;
        }

        var doc = XDocument.Load(manifesto);

        var logo = doc.Descendants()
            .Where(e => e.Name.LocalName == "VisualElements")
            .Select(e => e.Attribute("Square44x44Logo")?.Value)
            .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        // Alguns pacotes so trazem o logo da Store, em Properties.
        logo ??= doc.Descendants()
            .FirstOrDefault(e => e.Name.LocalName == "Logo")?.Value;

        return string.IsNullOrWhiteSpace(logo) ? null : logo.Replace('/', Path.DirectorySeparatorChar);
    }

    private static string? MelhorVariante(string declarado)
    {
        if (File.Exists(declarado))
        {
            return declarado;
        }

        var pasta = Path.GetDirectoryName(declarado);
        var nome = Path.GetFileNameWithoutExtension(declarado);

        if (pasta is null || !Directory.Exists(pasta))
        {
            return null;
        }

        var candidatos = Directory.GetFiles(pasta, nome + ".*.png");

        if (candidatos.Length == 0)
        {
            return null;
        }

        foreach (var sufixo in Preferidos)
        {
            var achado = candidatos.FirstOrDefault(c =>
                Path.GetFileNameWithoutExtension(c)
                    .Equals($"{nome}.{sufixo}", StringComparison.OrdinalIgnoreCase));

            if (achado is not null)
            {
                return achado;
            }
        }

        // Nenhum sufixo conhecido: fica com o maior arquivo, que costuma ser a arte de
        // maior resolucao e e melhor que nao mostrar nada.
        return candidatos
            .Where(c => !c.Contains("lightunplated", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => new FileInfo(c).Length)
            .FirstOrDefault();
    }

    private static ImageSource Carregar(string arquivo)
    {
        var imagem = new BitmapImage();

        imagem.BeginInit();
        imagem.UriSource = new Uri(arquivo);

        // Decodificar no tamanho de exibicao: alguns pacotes trazem arte de 256px, e
        // guardar tudo isso em memoria para desenhar 28px seria desperdicio em 31 linhas.
        imagem.DecodePixelWidth = LarguraDecodificada;
        imagem.CacheOption = BitmapCacheOption.OnLoad;
        imagem.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        imagem.EndInit();

        // Congelado para poder ser criado fora da thread da interface.
        imagem.Freeze();

        return imagem;
    }
}
