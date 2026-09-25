using System.Text;

namespace PhantonBoost.Games;

/// <summary>
/// Edicao cirurgica de arquivos no formato KeyValues da Valve (cs2_video.txt, localconfig.vdf).
/// <para>
/// Nao existe parser completo aqui de proposito. O localconfig.vdf guarda a configuracao
/// inteira da Steam do usuario; reserializar esse arquivo a partir de uma arvore nossa
/// arriscaria perder qualquer coisa que o parser nao entendesse. Trocar o valor de uma
/// linha especifica tem raio de explosao minimo.
/// </para>
/// </summary>
public static class KeyValuesText
{
    /// <summary>Le o valor de uma chave dentro do trecho indicado, ou <c>null</c> se nao existir.</summary>
    public static string? ReadValue(string text, string key, Range? within = null)
    {
        var (start, end) = Resolve(text, within);
        var line = FindValueLine(text, key, start, end);

        return line is null ? null : Unescape(line.Value.Value);
    }

    /// <summary>
    /// Troca o valor de uma chave que ja existe. Devolve <c>false</c> quando a chave nao
    /// esta la - e nesse caso nada e inventado, porque chave que o jogo nao escreveu
    /// costuma ser chave que o jogo nao le.
    /// </summary>
    public static bool TryReplaceValue(ref string text, string key, string newValue, Range? within = null)
    {
        var (start, end) = Resolve(text, within);
        var line = FindValueLine(text, key, start, end);

        if (line is null)
        {
            return false;
        }

        text = string.Concat(
            text.AsSpan(0, line.Value.ValueStart),
            Escape(newValue),
            text.AsSpan(line.Value.ValueStart + line.Value.RawLength));

        return true;
    }

    /// <summary>
    /// Insere uma chave logo apos a abertura do bloco indicado, copiando a indentacao
    /// da primeira linha existente. Usado so quando a chave realmente precisa nascer,
    /// como LaunchOptions num jogo que nunca teve nenhuma.
    /// </summary>
    public static void InsertIntoBlock(ref string text, Range block, string key, string value)
    {
        var (start, _) = Resolve(text, block);

        var brace = text.IndexOf('{', start);
        if (brace < 0)
        {
            return;
        }

        var lineEnd = text.IndexOf('\n', brace);
        if (lineEnd < 0)
        {
            return;
        }

        var indent = DetectIndent(text, lineEnd + 1);
        var inserted = $"{indent}\"{Escape(key)}\"\t\t\"{Escape(value)}\"\n";

        text = text.Insert(lineEnd + 1, inserted);
    }

    /// <summary>
    /// Encontra o trecho de um bloco aninhado, seguindo o caminho de nomes e contando
    /// chaves. Ex.: ["Software", "Valve", "Steam", "apps", "730"].
    /// </summary>
    public static Range? FindBlock(string text, params string[] path)
    {
        var searchFrom = 0;
        var searchTo = text.Length;

        foreach (var name in path)
        {
            var found = false;
            var from = searchFrom;

            while (!found)
            {
                var header = FindKeyToken(text, name, from, searchTo);
                if (header is null)
                {
                    return null;
                }

                from = header.Value.End;

                // A chave precisa ser mesmo de bloco. O localconfig.vdf tem linhas como
                // "730" "4a0000..." fora da secao de apps: aceitar a proxima chave que
                // aparecesse levaria a editar o bloco errado do arquivo do usuario.
                var brace = NextBraceIfBlock(text, header.Value.End, searchTo);
                if (brace < 0)
                {
                    continue;
                }

                var close = MatchBrace(text, brace);
                if (close < 0)
                {
                    return null;
                }

                searchFrom = brace;
                searchTo = close;
                found = true;
            }
        }

        return searchFrom..searchTo;
    }

    /// <summary>
    /// Posicao da chave de abertura quando a chave lida e de bloco. Devolve -1 quando o que
    /// vem depois e um valor, e nao um bloco.
    /// </summary>
    private static int NextBraceIfBlock(string text, int afterKey, int limit)
    {
        for (var i = afterKey; i < limit; i++)
        {
            switch (text[i])
            {
                case ' ' or '\t' or '\r' or '\n':
                    continue;
                case '{':
                    return i;
                default:
                    return -1;
            }
        }

        return -1;
    }

    private static (int Start, int End) Resolve(string text, Range? within) =>
        within is { } range
            ? (range.Start.GetOffset(text.Length), range.End.GetOffset(text.Length))
            : (0, text.Length);

    private readonly record struct ValueLine(string Value, int ValueStart, int RawLength);

    /// <summary>
    /// Localiza a forma <c>"chave" "valor"</c>. So considera chave em posicao de chave,
    /// nunca um texto igual que apareca dentro de um valor.
    /// </summary>
    private static ValueLine? FindValueLine(string text, string key, int start, int end)
    {
        var token = FindKeyToken(text, key, start, end);
        if (token is null)
        {
            return null;
        }

        var i = token.Value.End;

        while (i < end && text[i] is ' ' or '\t')
        {
            i++;
        }

        if (i >= end || text[i] != '"')
        {
            // Chave de bloco, nao de valor.
            return null;
        }

        var valueStart = i + 1;
        var valueEnd = FindClosingQuote(text, valueStart, end);

        return valueEnd < 0
            ? null
            : new ValueLine(text[valueStart..valueEnd], valueStart, valueEnd - valueStart);
    }

    private readonly record struct KeyToken(int Start, int End);

    private static KeyToken? FindKeyToken(string text, string key, int start, int end)
    {
        var needle = $"\"{Escape(key)}\"";
        var from = start;

        while (true)
        {
            var at = text.IndexOf(needle, from, Math.Max(0, end - from), StringComparison.Ordinal);
            if (at < 0)
            {
                return null;
            }

            if (IsAtKeyPosition(text, at))
            {
                return new KeyToken(at, at + needle.Length);
            }

            from = at + needle.Length;
        }
    }

    /// <summary>
    /// Uma chave so conta quando e a primeira coisa da linha. Isso evita casar com um
    /// texto identico que esteja do lado direito, dentro do valor de outra chave.
    /// </summary>
    private static bool IsAtKeyPosition(string text, int quoteIndex)
    {
        for (var i = quoteIndex - 1; i >= 0; i--)
        {
            switch (text[i])
            {
                case ' ' or '\t' or '\r':
                    continue;
                case '\n' or '{':
                    return true;
                default:
                    return false;
            }
        }

        return true;
    }

    private static int FindClosingQuote(string text, int from, int end)
    {
        for (var i = from; i < end; i++)
        {
            if (text[i] == '\\')
            {
                i++;
                continue;
            }

            if (text[i] == '"')
            {
                return i;
            }
        }

        return -1;
    }

    private static int MatchBrace(string text, int openBrace)
    {
        var depth = 0;

        for (var i = openBrace; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '"':
                    i = FindClosingQuote(text, i + 1, text.Length);
                    if (i < 0) { return -1; }
                    break;

                case '{':
                    depth++;
                    break;

                case '}':
                    depth--;
                    if (depth == 0) { return i; }
                    break;
            }
        }

        return -1;
    }

    private static string DetectIndent(string text, int lineStart)
    {
        var builder = new StringBuilder();

        for (var i = lineStart; i < text.Length && text[i] is ' ' or '\t'; i++)
        {
            builder.Append(text[i]);
        }

        return builder.Length > 0 ? builder.ToString() : "\t\t";
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string Unescape(string value) =>
        value.Replace("\\\"", "\"").Replace("\\\\", "\\");
}
