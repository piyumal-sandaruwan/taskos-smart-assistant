using MySqlConnector;
using TaskOS.Demo.Models;

namespace TaskOS.Demo.Data;

public sealed class IdeaRepository
{
    private readonly string _connectionString;

    public IdeaRepository()
    {
        var configured = Environment.GetEnvironmentVariable("TASKOS_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Set TASKOS_DB_CONNECTION to your MySQL connection string. See README.md.");
        var builder = new MySqlConnectionStringBuilder(configured) { ConnectionTimeout = 5, DefaultCommandTimeout = 5 };
        _connectionString = builder.ConnectionString;
    }

    public async Task<IReadOnlyList<Idea>> GetDueIdeasAsync(CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Title, ReminderDate FROM Ideas WHERE IsCompleted = FALSE AND ReminderDate < @Tomorrow ORDER BY ReminderDate ASC LIMIT 10";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Tomorrow", DateTime.Today.AddDays(1));
        var ideas = new List<Idea>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
      {
    var date = reader.GetDateTime("ReminderDate").Date;

    ideas.Add(new Idea
    {
        Id = reader.GetGuid("Id"),
        Title = reader.GetString("Title"),
        ReminderDate = date,
        ReminderLabel = date < DateTime.Today
            ? $"Overdue · {date:d}"
            : $"Due today · {date:d}"
    });
}
        return ideas;
    }

    public async Task MarkDoneAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Ideas SET IsCompleted = TRUE, IsSynced = FALSE, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @Id AND IsCompleted = FALSE";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Id", id.ToString());
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
            throw new InvalidOperationException("The idea was not updated. It may already be complete.");
    }
}
