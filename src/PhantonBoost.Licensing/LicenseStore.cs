using System.Text.Json;
using System.Text.Json.Serialization;

namespace PhantonBoost.Licensing;

/// <param name="DeviceToken">
/// Credencial desta maquina, recebida na autorizacao. Substitui a chave digitada:
/// e com ela que o app revalida sozinho, sem pedir login de novo.
/// </param>
/// <param name="Token">O token assinado que permite abrir sem internet.</param>
public sealed record StoredLicense
{
    [JsonPropertyName("tokenDispositivo")]
    public required string DeviceToken { get; init; }

    [JsonPropertyName("token")]
    public required string Token { get; init; }

    [JsonPropertyName("ultimaRevalidacao")]
    public DateTimeOffset LastCheck { get; init; }
}

/// <summary>
/// Guarda a licenca em disco, entre execucoes.
/// <para>
/// O arquivo nao e cifrado, e isso e uma escolha, nao um esquecimento. Os dois
/// segredos que ele guarda sao presos a esta maquina: o token assinado carrega a
/// impressao digital dela, e o token do dispositivo so e aceito junto com a mesma
/// impressao. Copiar o arquivo para outro PC nao serve de nada.
/// </para>
/// <para>
/// Cifrar com uma chave que tambem estaria no executavel daria aparencia de protecao
/// sem acrescentar nenhuma - e aparencia de protecao e pior que nenhuma, porque muda
/// as decisoes de quem vem depois.
/// </para>
/// </summary>
public sealed class LicenseStore(string? caminho = null)
{
    private static readonly JsonSerializerOptions Formato = new() { WriteIndented = true };

    private readonly string _arquivo = caminho
        ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "PhantonBoost", "licenca.json");

    /// <summary>
    /// Onde o arquivo mora. Nao se chama Path porque isso sombrearia System.IO.Path
    /// dentro desta classe, e o inicializador do campo passaria a chamar a si mesmo.
    /// </summary>
    public string FilePath => _arquivo;

    public StoredLicense? Read()
    {
        try
        {
            return File.Exists(_arquivo)
                ? JsonSerializer.Deserialize<StoredLicense>(File.ReadAllText(_arquivo))
                : null;
        }
        catch (Exception)
        {
            // Arquivo corrompido equivale a nao ter licenca: o app pede a chave de novo,
            // que e melhor do que abrir quebrado ou nao abrir.
            return null;
        }
    }

    public void Write(StoredLicense licenca)
    {
        var pasta = Path.GetDirectoryName(_arquivo);

        if (pasta is not null)
        {
            Directory.CreateDirectory(pasta);
        }

        // Grava em arquivo temporario e troca no final: queda de energia no meio da
        // escrita deixaria um JSON pela metade, e o cliente teria que digitar a chave
        // de novo sem ter feito nada errado.
        var temporario = _arquivo + ".tmp";

        File.WriteAllText(temporario, JsonSerializer.Serialize(licenca, Formato));
        File.Move(temporario, _arquivo, overwrite: true);
    }

    public void Clear()
    {
        try
        {
            File.Delete(_arquivo);
        }
        catch (Exception)
        {
            // Nao conseguir apagar nao pode travar a desativacao: o servidor ja soltou
            // a vaga, que e o que importa para o cliente.
        }
    }
}
