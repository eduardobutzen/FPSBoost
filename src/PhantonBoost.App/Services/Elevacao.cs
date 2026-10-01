using System.Diagnostics;
using System.Security.Principal;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.Services;

/// <summary>
/// Pede administrador ao abrir, em vez de exigir pelo manifesto.
/// <para>
/// O manifesto dizia <c>requireAdministrator</c>, e isso quebrou a instalacao: o
/// instalador roda sem elevacao e executa o proprio programa para criar atalho e
/// registrar a versao. O Windows recusa iniciar um executavel que exige administrador
/// a partir de um processo que nao e - erro 740, <c>ERROR_ELEVATION_REQUIRED</c>, que
/// apareceu na tela como "Instalacao Parcialmente Bem-sucedida".
/// </para>
/// <para>
/// Pedindo em codigo, o gancho do instalador roda e sai antes de qualquer pedido de
/// elevacao, e quem abre o painel continua vendo a mesma janela do Windows de sempre.
/// O painel nao funciona sem administrador - ele escreve em HKLM, mexe em servicos e
/// em plano de energia - entao a recusa termina o programa, em vez de abrir uma tela
/// onde nenhum botao funciona.
/// </para>
/// </summary>
public static class Elevacao
{
    public static bool Elevado()
    {
        using var identidade = WindowsIdentity.GetCurrent();

        return new WindowsPrincipal(identidade).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public enum Decisao
    {
        /// <summary>Ja esta elevado: segue para a janela.</summary>
        Seguir,

        /// <summary>Uma copia elevada assumiu. Esta instancia termina em silencio.</summary>
        Relancado,

        /// <summary>O usuario recusou a elevacao, ou ela falhou.</summary>
        Recusado,
    }

    /// <summary>
    /// Garante administrador, relancando o proprio programa quando preciso.
    /// </summary>
    /// <param name="jaElevado">Injetavel para teste; em producao vem de <see cref="Elevado"/>.</param>
    /// <param name="relancar">
    /// Injetavel para teste. Devolve <c>true</c> quando a copia elevada subiu.
    /// </param>
    public static Decisao Garantir(Func<bool>? jaElevado = null, Func<bool>? relancar = null)
    {
        if ((jaElevado ?? Elevado)())
        {
            return Decisao.Seguir;
        }

        return (relancar ?? Relancar)() ? Decisao.Relancado : Decisao.Recusado;
    }

    private static bool Relancar()
    {
        // ProcessPath e nao Assembly.Location: em publicacao de arquivo unico a
        // segunda vem vazia, e o relancamento apontaria para lugar nenhum.
        var programa = Environment.ProcessPath;

        if (string.IsNullOrEmpty(programa))
        {
            AppLog.Error("Nao sei qual executavel sou para pedir elevacao.");

            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo(programa)
            {
                // "runas" e o que faz o Windows mostrar a janela de permissao.
                // Exige UseShellExecute: sem ela o verbo e ignorado em silencio.
                Verb = "runas",
                UseShellExecute = true,
            });

            return true;
        }
        catch (Exception ex)
        {
            // Quase sempre e o usuario clicando em Nao. Nao e erro do programa.
            AppLog.Info($"Elevacao recusada: {ex.Message}");

            return false;
        }
    }
}
