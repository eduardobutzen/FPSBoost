using System.Text.Json;
using System.Text.Json.Serialization;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.Core.Engine;

/// <summary>
/// Persistencia das sessoes de aplicacao. Um arquivo JSON por sessao, em ProgramData.
/// Nada e apagado automaticamente: o historico e a garantia do usuario de poder voltar atras.
/// </summary>
/// <param name="directory">
/// Pasta dos snapshots. Só é informada em teste; em produção usa sempre ProgramData.
/// </param>
public sealed class SnapshotStore(string? directory = null)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly string _directory = directory ?? AppPaths.Snapshots;

    /// <summary>
    /// Grava a sessao em disco. Chamada ANTES da primeira escrita no sistema, e de novo ao
    /// final: se o app morrer no meio da aplicacao, o que ja foi capturado continua reversivel.
    /// </summary>
    public void Save(ApplySession session)
    {
        Directory.CreateDirectory(_directory);

        var path = PathFor(session.Id);
        var temp = path + ".tmp";

        // Escrita em dois passos: um arquivo truncado pela metade seria pior do que nenhum.
        File.WriteAllText(temp, JsonSerializer.Serialize(session, Json));
        File.Move(temp, path, overwrite: true);
    }

    public IReadOnlyList<ApplySession> LoadAll()
    {
        Directory.CreateDirectory(_directory);

        var sessions = new List<ApplySession>();

        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            try
            {
                var session = JsonSerializer.Deserialize<ApplySession>(File.ReadAllText(file), Json);
                if (session is not null)
                {
                    sessions.Add(session);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"Snapshot ilegivel, ignorado: {file}", ex);
            }
        }

        return sessions
            .OrderByDescending(s => s.StartedAt)
            .ToList();
    }

    public void MarkReverted(ApplySession session) =>
        Save(session with { RevertedAt = DateTimeOffset.Now });

    private string PathFor(string sessionId) =>
        Path.Combine(_directory, $"{sessionId}.json");
}
