using CoursePortal.Models.Interfaces;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CoursePortal.Models.Repositories;

public class CourseMessageRepository : ICourseMessageRepository
{
    private readonly string _connectionString;

    public CourseMessageRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqliteConnection CreateConnection() => new(_connectionString);

    public async Task<IEnumerable<CourseMessage>> GetByCourseId(int courseId)
    {
        await using var db = CreateConnection();
        return await db.QueryAsync<CourseMessage>(
            """
            SELECT * FROM CourseMessages
            WHERE CourseId = @courseId
            ORDER BY SentAt ASC, MessageId ASC;
            """,
            new { courseId });
    }

    public async Task<IEnumerable<CourseMessage>> GetRecent(int take)
    {
        await using var db = CreateConnection();
        return await db.QueryAsync<CourseMessage>(
            """
            SELECT * FROM CourseMessages
            ORDER BY SentAt DESC, MessageId DESC
            LIMIT @take;
            """,
            new { take });
    }

    public async Task<int> CountAll()
    {
        await using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM CourseMessages;");
    }

    public async Task<CourseMessage> AddMessage(CourseMessage message)
    {
        await using var db = CreateConnection();
        const string sql = """
            INSERT INTO CourseMessages
            (CourseId, SenderUserId, SenderName, SenderRole, Body, SentAt)
            VALUES
            (@CourseId, @SenderUserId, @SenderName, @SenderRole, @Body, @SentAt);
            SELECT last_insert_rowid();
            """;
        message.MessageId = await db.ExecuteScalarAsync<int>(sql, message);
        return message;
    }
}
