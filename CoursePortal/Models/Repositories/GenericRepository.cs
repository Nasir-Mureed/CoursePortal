using CoursePortal.Models.Interfaces;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CoursePortal.Models.Repositories;

public class GenericRepository<T> : IGenericRepository<T>
    where T : class
{
    private readonly string _connectionString;

    public GenericRepository(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("DefaultConnection")!;
    }

    protected SqliteConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }

    public async Task<IEnumerable<T>> GetAll()
    {
        await using var db = CreateConnection();

        var tableName = typeof(T).Name + "s";

        return await db.QueryAsync<T>(
            $"SELECT * FROM {tableName};");
    }

    public async Task<T?> GetById(int id)
    {
        await using var db = CreateConnection();

        var tableName = typeof(T).Name + "s";
        var keyName = typeof(T).Name + "Id";

        return await db.QueryFirstOrDefaultAsync<T>(
            $"SELECT * FROM {tableName} WHERE {keyName} = @id;",
            new { id });
    }

    public async Task Add(T entity)
    {
        await using var db = CreateConnection();

        var tableName = typeof(T).Name + "s";

        var properties = typeof(T)
            .GetProperties()
            .Where(p => p.Name != typeof(T).Name + "Id");

        var columns = string.Join(", ", properties.Select(p => p.Name));
        var values = string.Join(", ", properties.Select(p => "@" + p.Name));

        var sql = $"""
            INSERT INTO {tableName} ({columns})
            VALUES ({values});
            """;

        await db.ExecuteAsync(sql, entity);
    }

    public async Task Update(T entity)
    {
        await using var db = CreateConnection();

        var tableName = typeof(T).Name + "s";
        var keyName = typeof(T).Name + "Id";

        var properties = typeof(T)
            .GetProperties()
            .Where(p => p.Name != keyName);

        var setClause = string.Join(
            ", ",
            properties.Select(p => $"{p.Name} = @{p.Name}"));

        var sql = $"""
            UPDATE {tableName}
            SET {setClause}
            WHERE {keyName} = @{keyName};
            """;

        await db.ExecuteAsync(sql, entity);
    }

    public async Task Delete(int id)
    {
        await using var db = CreateConnection();

        var tableName = typeof(T).Name + "s";
        var keyName = typeof(T).Name + "Id";

        await db.ExecuteAsync(
            $"DELETE FROM {tableName} WHERE {keyName} = @id;",
            new { id });
    }
}