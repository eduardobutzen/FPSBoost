using System.Globalization;

namespace PhantonBoost.Core.Infrastructure;

/// <summary>
/// Tamanho em bytes escrito do jeito que o usuario le.
/// <para>
/// Usa multiplos de 1024, como o Explorador de Arquivos do Windows: mostrar um numero
/// diferente do que o proprio sistema mostra para a mesma pasta so geraria desconfianca
/// num painel que promete medir direito.
/// </para>
/// </summary>
public static class ByteText
{
    private static readonly string[] Unidades = ["B", "KB", "MB", "GB", "TB"];

    public static string Format(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        double valor = bytes;
        var unidade = 0;

        while (valor >= 1024 && unidade < Unidades.Length - 1)
        {
            valor /= 1024;
            unidade++;
        }

        // Uma casa decimal a partir de MB; abaixo disso a fracao nao diz nada.
        var casas = unidade >= 2 && valor < 100 ? 1 : 0;

        return string.Create(CultureInfo.CurrentCulture, $"{Math.Round(valor, casas)} {Unidades[unidade]}");
    }
}
