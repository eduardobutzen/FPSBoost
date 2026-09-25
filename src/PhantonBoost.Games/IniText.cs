namespace PhantonBoost.Games;

/// <summary>
/// Edicao cirurgica de arquivos .ini de jogo.
/// <para>
/// A busca e pelo arquivo inteiro, sem exigir a secao certa, porque motores Unreal movem
/// as mesmas chaves entre secoes de uma versao para outra. Trocar o valor de uma chave que
/// ja existe funciona nas duas situacoes; adivinhar a secao, nao.
/// </para>
/// </summary>
public static class IniText
{
    public static string? ReadValue(string text, string key)
    {
        foreach (var line in text.Split('\n'))
        {
            if (TrySplit(line, key, out var value))
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>
    /// Troca o valor de uma chave existente. Chave ausente devolve <c>false</c> e nada e
    /// criado: chave que o jogo nao escreveu costuma ser chave que o jogo nao le.
    /// </summary>
    public static bool TryReplaceValue(ref string text, string key, string newValue)
    {
        var lines = text.Split('\n');
        var changed = false;

        for (var i = 0; i < lines.Length; i++)
        {
            if (!TrySplit(lines[i], key, out _))
            {
                continue;
            }

            var carriageReturn = lines[i].EndsWith('\r') ? "\r" : string.Empty;
            var indent = lines[i][..(lines[i].Length - lines[i].TrimStart().Length)];

            lines[i] = $"{indent}{key}={newValue}{carriageReturn}";
            changed = true;
        }

        if (changed)
        {
            text = string.Join('\n', lines);
        }

        return changed;
    }

    private static bool TrySplit(string line, string key, out string value)
    {
        value = string.Empty;

        var trimmed = line.TrimStart();
        if (trimmed.StartsWith(';') || trimmed.StartsWith('#'))
        {
            return false;
        }

        var equals = trimmed.IndexOf('=');
        if (equals < 0)
        {
            return false;
        }

        if (!trimmed[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        value = trimmed[(equals + 1)..].TrimEnd('\r', '\n').Trim();
        return true;
    }
}
