using PhantonBoost.Licensing;

namespace PhantonBoost.App.Services;

/// <summary>
/// A conta de quem esta usando o app.
/// <para>
/// Existe porque a janela principal e criada pelo XAML, com construtor sem parametros:
/// o <see cref="LicenseService"/> nasce em <c>App.xaml.cs</c>, antes dela, e nao tem
/// como ser entregue pelo construtor sem trocar a forma como a janela e montada.
/// </para>
/// <para>
/// E um ponto global, com o cheiro que isso tem. A troca seria injetar dependencia no
/// app inteiro - um refatoramento que nao cabe junto de uma mudanca de tela. Fica
/// pequeno de proposito: so guarda o servico e o ultimo perfil lido.
/// </para>
/// </summary>
public static class Sessao
{
    public static LicenseService? Licencas { get; set; }

    /// <summary>
    /// O ultimo perfil lido do servidor, ou <c>null</c> enquanto ninguem leu.
    /// <para>
    /// Guardado para a tela nao piscar: a janela abre com o que ja sabe e troca quando
    /// a resposta chega, em vez de ficar vazia esperando a rede.
    /// </para>
    /// </summary>
    public static AccountProfile? Perfil { get; private set; }

    /// <summary>
    /// Busca o perfil e avisa quem estiver ouvindo.
    /// <para>
    /// Nunca lanca e nunca bloqueia a abertura: se nao der, o app segue com o nome do
    /// Windows. Foto de perfil nao e motivo para ninguem ficar de fora do programa que
    /// pagou.
    /// </para>
    /// </summary>
    public static async Task<AccountProfile?> CarregarPerfilAsync(CancellationToken ct = default)
    {
        if (Licencas is null)
        {
            return null;
        }

        var perfil = await Licencas.ProfileAsync(ct);

        if (perfil is null)
        {
            return Perfil;
        }

        Perfil = perfil;
        PerfilMudou?.Invoke(perfil);

        return perfil;
    }

    /// <summary>Disparado quando o perfil chega ou muda. A janela escuta para redesenhar.</summary>
    public static event Action<AccountProfile>? PerfilMudou;
}
