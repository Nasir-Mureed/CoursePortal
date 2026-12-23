using CoursePortal.Models.Interfaces;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CoursePortal.Models.Repositories;

public class CourseAnnouncementRepository : ICourseAnnouncementRepository
{
    private readonly string _connectionString;

    public CourseAnnouncementRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqliteConnection CreateConnection() => new(_connectionString);

    public async Task<IEnumerable<CourseAnnouncement>> GetByCourseId(int courseId)
    {
        await using var db = CreateConnection();
        return await db.QueryAsync<CourseAnnouncement>(
            """
            SELECT * FROM CourseAnnouncements
            WHERE CourseId = @courseId
            ORDER BY PostedAt DESC, AnnouncementId DESC;
            """,
            new { courseId });
    }

    public async Task<IEnumerable<CourseAnnouncement>> GetAll()
    {
        await using var db = CreateConnection();
        return await db.QueryAsync<CourseAnnouncement>(
            """
            SELECT * FROM CourseAnnouncements
            ORDER BY PostedAt DESC, AnnouncementId DESC;
            """);
    }

    public async Task<int> CountAll()
    {
        await using var db = CreateConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM CourseAnnouncements;");
    }

    public async Task<CourseAnnouncement> AddAnnouncement(CourseAnnouncement announcement)
    {
        await using var db = CreateConnection();
        const string sql = """
            INSERT INTO CourseAnnouncements
            (CourseId, MentorUserId, Title, Body, PostedAt)
            VALUES
            (@CourseId, @MentorUserId, @Title, @Body, @PostedAt);
            SELECT last_insert_rowid();
            """;
        announcement.AnnouncementId = await db.ExecuteScalarAsync<int>(sql, announcement);
        return announcement;
    }
}
