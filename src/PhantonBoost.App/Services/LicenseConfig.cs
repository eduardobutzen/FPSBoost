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
        Environment.GetEnvironmentVariable("PHANTONBOOST_API") ?? "https://fpsboost-five.vercel.app/");

    /// <summary>
    /// Chaves aceitas, em ordem. Mais de uma existe para permitir rotacao: durante a
    /// troca o app aceita a antiga e a nova, e so depois a antiga sai da lista.
    /// </summary>
    public static IReadOnlyList<string> PublicKeys { get; } =
    [
        // Producao. Gerada separadamente da de desenvolvimento: chave que
        // circulou em maquina de dev nao assina licenca de cliente pagante.
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEPhJ0frHmeWxLCmXQtFYaqwFeAMVoC7F65bVvVsrg8M02no3s89tonsyBRkUym2F3MwmZh4npTvn5QXqQlpIjfQ=="
    ];
}
