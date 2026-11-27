using CinemaTix.Models;
using Microsoft.Data.SqlClient;

namespace CinemaTix.Data;

// Các thao tác SQL dùng chung, giúp Controller không phải viết lặp.
public class Db
{
    private readonly string _connection;
    public Db(IConfiguration config) => _connection = config.GetConnectionString("CinemaTix")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối CinemaTix.");

    public SqlConnection Open()
    {
        var db = new SqlConnection(_connection);
        db.Open();
        return db;
    }

    public static SqlCommand Command(SqlConnection db, string sql, params (string Name, object? Value)[] args)
        => Command(db, null, sql, args);

    public static SqlCommand Command(SqlConnection db, SqlTransaction? tran, string sql,
        params (string Name, object? Value)[] args)
    {
        var cmd = new SqlCommand(sql, db, tran);
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public static bool Exists(SqlConnection db, string sql, params (string, object?)[] args)
    {
        using var cmd = Command(db, sql, args);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    // Cột SELECT phải theo đúng thứ tự bên dưới.
    public const string MovieColumns = "MovieID,MovieName,Duration,Genre,ReleaseDate,Status,Description,Image";
    public static Movie ReadMovie(SqlDataReader r) => new()
    {
        MovieID = r.GetInt32(0), MovieName = r.GetString(1), Duration = r.GetInt32(2),
        Genre = r.IsDBNull(3) ? "" : r.GetString(3),
        ReleaseDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
        Status = r.IsDBNull(5) ? "" : r.GetString(5),
        Description = r.IsDBNull(6) ? "" : r.GetString(6),
        Image = r.IsDBNull(7) ? null : r.GetString(7)
    };

    public static Showtime ReadShowtime(SqlDataReader r) => new()
    {
        ShowtimeID = r.GetInt32(0), MovieID = r.GetInt32(1), ShowDate = r.GetDateTime(2),
        StartTime = r.GetTimeSpan(3), EndTime = r.GetTimeSpan(4), Price = r.GetDecimal(5)
    };
}
