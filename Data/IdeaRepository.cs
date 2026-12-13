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
        command.CommandText = "SELECT Id, Title, Description, ReminderDate, IsCompleted FROM Ideas WHERE IsCompleted = FALSE AND ReminderDate < @Tomorrow ORDER BY ReminderDate ASC LIMIT 10";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Tomorrow", DateTime.Today.AddDays(1));
        var ideas = new List<Idea>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var date = reader.GetDateTime("ReminderDate").Date;
            ideas.Add(new Idea
            {
                Id = reader.GetGuid("Id"), Title = reader.GetString("Title"), ReminderDate = date,
                Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString("Description"),
                IsCompleted = reader.GetBoolean("IsCompleted"),
                ReminderLabel = date < DateTime.Today ? $"Overdue · {date:d}" : $"Due today · {date:d}"
            });
        }
        return ideas;
    }

    public async Task<(int Total, int Active, int Scheduled, int Completed)> GetStatisticsAsync(CancellationToken ct)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*), COALESCE(SUM(IsCompleted = FALSE AND ReminderDate < @Tomorrow),0), COALESCE(SUM(IsCompleted = FALSE AND ReminderDate >= @Tomorrow),0), COALESCE(SUM(IsCompleted = TRUE),0) FROM Ideas";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Tomorrow", DateTime.Today.AddDays(1));
        await using var reader = await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return (Convert.ToInt32(reader.GetValue(0)), Convert.ToInt32(reader.GetValue(1)), Convert.ToInt32(reader.GetValue(2)), Convert.ToInt32(reader.GetValue(3)));
    }

    public async Task<IReadOnlyList<Idea>> GetIdeasAsync(string section, string search, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        var where = section switch
        {
            "Scheduled" => "IsCompleted = FALSE AND ReminderDate >= @Tomorrow",
            "Completed" => "IsCompleted = TRUE",
            "Idea Vault" => "1 = 1",
            _ => "IsCompleted = FALSE"
        };
        command.CommandText = $"SELECT Id, Title, Description, ReminderDate, IsCompleted FROM Ideas WHERE {where} AND (@Search = '' OR Title LIKE @Pattern OR Description LIKE @Pattern) ORDER BY IsCompleted, ReminderDate, Title LIMIT 500";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Tomorrow", DateTime.Today.AddDays(1));
        command.Parameters.AddWithValue("@Search", search);
        command.Parameters.AddWithValue("@Pattern", $"%{search}%");
        var result = new List<Idea>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var date = reader.GetDateTime("ReminderDate").Date;
            result.Add(new Idea { Id = reader.GetGuid("Id"), Title = reader.GetString("Title"), Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString("Description"), ReminderDate = date, IsCompleted = reader.GetBoolean("IsCompleted"), ReminderLabel = date < DateTime.Today ? $"Overdue · {date:d}" : date == DateTime.Today ? $"Due today · {date:d}" : $"Scheduled · {date:d}" });
        }
        return result;
    }

    public async Task SaveIdeaAsync(Idea idea, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Ideas (Id, Title, Description, ReminderDate, IsCompleted, IsSynced, CreatedAt, UpdatedAt) VALUES (@Id, @Title, @Description, @ReminderDate, FALSE, FALSE, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP) ON DUPLICATE KEY UPDATE Title=@Title, Description=@Description, ReminderDate=@ReminderDate, IsSynced=FALSE, UpdatedAt=CURRENT_TIMESTAMP";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Id", idea.Id.ToString()); command.Parameters.AddWithValue("@Title", idea.Title); command.Parameters.AddWithValue("@Description", (object?)idea.Description ?? DBNull.Value); command.Parameters.AddWithValue("@ReminderDate", idea.ReminderDate.Date);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task SetCompletedAsync(Guid id, bool completed, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Ideas SET IsCompleted=@Completed, IsSynced=FALSE, UpdatedAt=CURRENT_TIMESTAMP WHERE Id=@Id";
        command.CommandTimeout = 5; command.Parameters.AddWithValue("@Completed", completed); command.Parameters.AddWithValue("@Id", id.ToString());
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteIdeaAsync(Guid id, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Ideas WHERE Id=@Id"; command.CommandTimeout = 5; command.Parameters.AddWithValue("@Id", id.ToString());
        await command.ExecuteNonQueryAsync(ct);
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

    public async Task<Idea?> GetIdeaPreviewAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Title, Description, AiSummary, ReminderDate, IsCompleted FROM Ideas WHERE Id = @Id LIMIT 1";
        command.CommandTimeout = 5;
        command.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var date = reader.GetDateTime("ReminderDate").Date;
        return new Idea
        {
            Id = reader.GetGuid("Id"), Title = reader.GetString("Title"), ReminderDate = date,
            ReminderLabel = date < DateTime.Today ? $"Overdue · {date:d}" : date == DateTime.Today ? $"Due today · {date:d}" : $"Scheduled · {date:d}",
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString("Description"),
            AiSummary = reader.IsDBNull(reader.GetOrdinal("AiSummary")) ? "" : reader.GetString("AiSummary"),
            IsCompleted = reader.GetBoolean("IsCompleted")
        };
    }
}
