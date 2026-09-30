namespace PhantonBoost.App.Services;

/// <summary>
/// De onde o app fala com o servidor de licenca, e em quem ele confia.
/// <para>
/// A chave publica fica embutida no executavel de proposito: ela nao e segredo - com
/// ela so da para <b>conferir</b> assinatura, nunca criar uma. Quem assina e a privada,
/// que vive so no servidor. Decompilar o app nao gera licenca.
/// </para>
/// </summary>
public static class LicenseConfig
{
    /// <summary>
    /// Endereco da API. Em desenvolvimento aponta para o Next local; na build de
    /// producao vem do dominio, definido no momento de publicar.
    /// </summary>
    public static Uri BaseAddress { get; } = new(
        Environment.GetEnvironmentVariable("PHANTONBOOST_API") ?? "http://localhost:3000/");

    /// <summary>
    /// Chaves aceitas, em ordem. Mais de uma existe para permitir rotacao: durante a
    /// troca o app aceita a antiga e a nova, e so depois a antiga sai da lista.
    /// </summary>
    public static IReadOnlyList<string> PublicKeys { get; } =
    [
        // Desenvolvimento. Ao publicar, esta linha e trocada pela chave de producao -
        // chave que circulou em maquina de desenvolvimento nao assina cliente pagante.
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEoAYwOPy9wYvQz4ILOTJWoBgmr20Xc6/aXqFrBECxedBj5hqIKUecuFlBsKfxqnqmNZJGjlTerUtdi+VijIr4PQ=="
    ];
}
