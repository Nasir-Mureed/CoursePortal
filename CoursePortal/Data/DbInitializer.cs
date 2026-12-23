using CoursePortal.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace CoursePortal.Data;

public static class DbInitializer
{
    // Create app tables + seed sample courses (not users)
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var connectionString = config.GetConnectionString("DefaultConnection")!;

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        var sql = """
            CREATE TABLE IF NOT EXISTS Categories (
                CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
                CategoryName TEXT NOT NULL,
                Description TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Courses (
                CourseId INTEGER PRIMARY KEY AUTOINCREMENT,
                CourseName TEXT NOT NULL,
                CourseCode TEXT NOT NULL,
                Description TEXT,
                Credits INTEGER NOT NULL DEFAULT 0,
                Duration TEXT,
                Category TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedDate TEXT NOT NULL,
                MentorUserId TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS Students (
                StudentId INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT,
                Email TEXT,
                FirstName TEXT NOT NULL,
                LastName TEXT,
                DateOfBirth TEXT,
                Gender TEXT,
                PhoneNumber TEXT,
                Address TEXT,
                ProfilePicture TEXT,
                RegistrationDate TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Instructors (
                InstructorId INTEGER PRIMARY KEY AUTOINCREMENT,
                FirstName TEXT NOT NULL,
                LastName TEXT,
                Email TEXT,
                PhoneNumber TEXT,
                Specialization TEXT,
                Bio TEXT,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Enrollments (
                EnrollmentId INTEGER PRIMARY KEY AUTOINCREMENT,
                StudentId INTEGER NOT NULL,
                CourseId INTEGER NOT NULL,
                EnrollmentDate TEXT NOT NULL,
                Status TEXT NOT NULL,
                CompletionDate TEXT,
                Grade TEXT,
                SectionalMarks REAL,
                MidtermMarks REAL,
                FinalMarks REAL
            );

            CREATE TABLE IF NOT EXISTS CourseMessages (
                MessageId INTEGER PRIMARY KEY AUTOINCREMENT,
                CourseId INTEGER NOT NULL,
                SenderUserId TEXT NOT NULL,
                SenderName TEXT NOT NULL,
                SenderRole TEXT NOT NULL,
                Body TEXT NOT NULL,
                SentAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS CourseAnnouncements (
                AnnouncementId INTEGER PRIMARY KEY AUTOINCREMENT,
                CourseId INTEGER NOT NULL,
                MentorUserId TEXT NOT NULL,
                Title TEXT NOT NULL,
                Body TEXT NOT NULL,
                PostedAt TEXT NOT NULL
            );
            """;

        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        await EnsureColumnAsync(connection, "Courses", "MentorUserId", "TEXT NOT NULL DEFAULT ''");
        await EnsureColumnAsync(connection, "Enrollments", "SectionalMarks", "REAL");
        await EnsureColumnAsync(connection, "Enrollments", "MidtermMarks", "REAL");
        await EnsureColumnAsync(connection, "Enrollments", "FinalMarks", "REAL");
        await DeduplicateEnrollmentsAsync(connection);

        await using (var indexCmd = connection.CreateCommand())
        {
            indexCmd.CommandText = """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_Enrollments_Student_Course
                ON Enrollments(StudentId, CourseId);
                """;
            await indexCmd.ExecuteNonQueryAsync();
        }

        // Seed a few courses if the table is empty
        await using (var countCmd = connection.CreateCommand())
        {
            countCmd.CommandText = "SELECT COUNT(*) FROM Courses;";
            var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            if (count == 0)
            {
                await using var seedCmd = connection.CreateCommand();
                seedCmd.CommandText = """
                    INSERT INTO Categories (CategoryName, Description, IsActive) VALUES
                    ('Computer Science', 'CS courses', 1),
                    ('Software Engineering', 'SE courses', 1);

                    INSERT INTO Courses
                    (CourseName, CourseCode, Description, Credits, Duration, Category, IsActive, CreatedDate, MentorUserId)
                    VALUES
                    ('Web Development', 'CS101', 'Build modern web apps', 3, '12 weeks', 'Computer Science', 1, datetime('now'), ''),
                    ('Database Systems', 'CS201', 'SQL and data modeling', 3, '10 weeks', 'Computer Science', 1, datetime('now'), ''),
                    ('Software Engineering', 'SE301', 'Design and delivery', 4, '14 weeks', 'Software Engineering', 1, datetime('now'), '');

                    INSERT INTO Instructors
                    (FirstName, LastName, Email, PhoneNumber, Specialization, Bio, IsActive)
                    VALUES
                    ('Alex', 'Morgan', 'alex@courseportal.com', '000-0000', 'Web & Databases', 'Senior mentor', 1);
                    """;
                await seedCmd.ExecuteNonQueryAsync();
            }
        }

        // Ensure Student, Mentor, and Admin roles exist
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { RoleHomeRedirect.Student, RoleHomeRedirect.Mentor, RoleHomeRedirect.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await SeedDefaultAdminAsync(services);
        await BackfillCourseOwnersAsync(connection);
    }

    private static async Task EnsureColumnAsync(
        SqliteConnection connection, string table, string column, string definition)
    {
        await using var infoCmd = connection.CreateCommand();
        infoCmd.CommandText = $"PRAGMA table_info({table});";
        await using var reader = await infoCmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return;
        }

        await using var alterCmd = connection.CreateCommand();
        alterCmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
        await alterCmd.ExecuteNonQueryAsync();
    }

    private static async Task DeduplicateEnrollmentsAsync(SqliteConnection connection)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            DELETE FROM Enrollments
            WHERE EnrollmentId NOT IN (
                SELECT MIN(EnrollmentId) FROM Enrollments GROUP BY StudentId, CourseId
            );
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task SeedDefaultAdminAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await userManager.FindByEmailAsync(AdminSeed.DefaultEmail);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = AdminSeed.DefaultEmail,
                Email = AdminSeed.DefaultEmail,
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(admin, AdminSeed.DefaultPassword);
            if (!created.Succeeded)
            {
                var errors = string.Join("; ", created.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Could not create the default admin: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, RoleHomeRedirect.Admin))
            await userManager.AddToRoleAsync(admin, RoleHomeRedirect.Admin);
    }

    private static async Task BackfillCourseOwnersAsync(SqliteConnection connection)
    {
        await using var mentorCmd = connection.CreateCommand();
        mentorCmd.CommandText = """
            SELECT u.Id
            FROM AspNetUsers u
            INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
            INNER JOIN AspNetRoles r ON r.Id = ur.RoleId
            WHERE r.Name = 'Mentor'
            ORDER BY u.Id
            LIMIT 1;
            """;
        var mentorId = await mentorCmd.ExecuteScalarAsync() as string;
        if (string.IsNullOrEmpty(mentorId))
            return;

        await using var updateCmd = connection.CreateCommand();
        updateCmd.CommandText = """
            UPDATE Courses
            SET MentorUserId = @mentorId
            WHERE MentorUserId IS NULL OR MentorUserId = '';
            """;
        updateCmd.Parameters.AddWithValue("@mentorId", mentorId);
        await updateCmd.ExecuteNonQueryAsync();
    }
}
