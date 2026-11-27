using CinemaTix.Data;
using CinemaTix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CinemaTix.Controllers;

public class AdminController(Db db, IWebHostEnvironment environment) : Controller
{
    private bool IsAdmin() => HttpContext.Session.GetInt32("UserID") != null &&
                              HttpContext.Session.GetString("Role") == "Admin";

    private IActionResult BackWithError(string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        var movies = new List<Movie>();
        var showtimes = new List<Showtime>();
        using var connection = db.Open();
        using (var cmd = Db.Command(connection, $"SELECT {Db.MovieColumns} FROM Movies ORDER BY MovieID DESC"))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) movies.Add(Db.ReadMovie(r));

        using (var cmd = Db.Command(connection,
            @"SELECT S.ShowtimeID,S.MovieID,S.ShowDate,S.StartTime,S.EndTime,S.Price,M.MovieName
              FROM Showtimes S JOIN Movies M ON M.MovieID=S.MovieID ORDER BY S.ShowDate DESC,S.StartTime"))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
            {
                var item = Db.ReadShowtime(r);
                item.MovieName = r.GetString(6);
                showtimes.Add(item);
            }
        ViewBag.Showtimes = showtimes;
        return View(movies);
    }

    [HttpGet]
    public IActionResult Edit(int id = 0)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        if (id == 0) return View(new Movie { Status = "Đang chiếu" });
        using var connection = db.Open();
        using var cmd = Db.Command(connection, $"SELECT {Db.MovieColumns} FROM Movies WHERE MovieID=@id", ("@id", id));
        using var r = cmd.ExecuteReader();
        return r.Read() ? View(Db.ReadMovie(r)) : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Movie movie, IFormFile? imageFile)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        if (movie.MovieID < 0) return BadRequest();
        using var connection = db.Open();

        // Ảnh cũ lấy từ SQL, không nhận đường dẫn ảnh do trình duyệt gửi lên.
        if (movie.MovieID > 0)
        {
            using var old = Db.Command(connection, "SELECT Image FROM Movies WHERE MovieID=@id", ("@id", movie.MovieID));
            var value = old.ExecuteScalar();
            if (value is null) return NotFound();
            movie.Image = value == DBNull.Value ? null : (string)value;
        }
        else movie.Image = null;

        if (string.IsNullOrWhiteSpace(movie.MovieName) || movie.MovieName.Length > 200 ||
            movie.Duration <= 0 || (movie.Genre?.Length ?? 0) > 100 ||
            movie.Status is not ("Đang chiếu" or "Sắp chiếu"))
        {
            ViewBag.Error = "Tên, thời lượng hoặc trạng thái phim không hợp lệ.";
            return View(movie);
        }

        if (imageFile is { Length: > 0 })
        {
            string ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (imageFile.Length > 5 * 1024 * 1024 || ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            {
                ViewBag.Error = "Ảnh phải là JPG, PNG hoặc WEBP và không quá 5 MB.";
                return View(movie);
            }
            string folder = Path.Combine(environment.WebRootPath, "images");
            Directory.CreateDirectory(folder);
            string file = $"{Guid.NewGuid():N}{ext}";
            await using var stream = new FileStream(Path.Combine(folder, file), FileMode.CreateNew);
            await imageFile.CopyToAsync(stream);
            movie.Image = file;
        }

        string sql = movie.MovieID == 0
            ? @"INSERT INTO Movies (MovieName,Duration,Genre,ReleaseDate,Status,Description,Image)
                VALUES (@name,@duration,@genre,@date,@status,@description,@image)"
            : @"UPDATE Movies SET MovieName=@name,Duration=@duration,Genre=@genre,ReleaseDate=@date,
                Status=@status,Description=@description,Image=@image WHERE MovieID=@id";
        using var cmd = Db.Command(connection, sql,
            ("@name", movie.MovieName.Trim()), ("@duration", movie.Duration),
            ("@genre", movie.Genre), ("@date", movie.ReleaseDate?.Date),
            ("@status", movie.Status), ("@description", movie.Description),
            ("@image", movie.Image), ("@id", movie.MovieID));
        cmd.ExecuteNonQuery();
        TempData["Message"] = "Đã lưu thông tin phim.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        try
        {
            using var connection = db.Open();
            using var cmd = Db.Command(connection, "DELETE FROM Movies WHERE MovieID=@id", ("@id", id));
            cmd.ExecuteNonQuery();
            TempData["Message"] = "Đã xóa phim.";
        }
        catch (SqlException) { TempData["Error"] = "Không thể xóa phim có suất chiếu liên quan."; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult EditShowtime(Showtime showtime)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        if (showtime.MovieID <= 0 || showtime.Price <= 0 ||
            showtime.EndTime <= showtime.StartTime || showtime.ShowDate == default)
            return BackWithError("Thông tin suất chiếu không hợp lệ.");

        using var connection = db.Open();
        if (!Db.Exists(connection, "SELECT COUNT(*) FROM Movies WHERE MovieID=@id", ("@id", showtime.MovieID)))
            return BackWithError("Phim không tồn tại.");
        if (Db.Exists(connection,
            "SELECT COUNT(*) FROM Showtimes WHERE ShowDate=@d AND StartTime<@end AND EndTime>@start",
            ("@d", showtime.ShowDate.Date), ("@start", showtime.StartTime), ("@end", showtime.EndTime)))
            return BackWithError("Khoảng giờ này đã có suất chiếu khác.");
        if (!Db.Exists(connection,
            @"SELECT CASE WHEN @d>CAST(GETDATE() AS date) OR
                (@d=CAST(GETDATE() AS date) AND @start>CAST(GETDATE() AS time)) THEN 1 ELSE 0 END",
            ("@d", showtime.ShowDate.Date), ("@start", showtime.StartTime)))
            return BackWithError("Giờ bắt đầu phải ở trong tương lai.");

        using var cmd = Db.Command(connection,
            "INSERT INTO Showtimes (MovieID,ShowDate,StartTime,EndTime,Price) VALUES (@m,@d,@s,@e,@p)",
            ("@m", showtime.MovieID), ("@d", showtime.ShowDate.Date),
            ("@s", showtime.StartTime), ("@e", showtime.EndTime), ("@p", showtime.Price));
        cmd.ExecuteNonQuery();
        TempData["Message"] = "Đã thêm suất chiếu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DeleteShowtime(int id)
    {
        if (!IsAdmin()) return RedirectToAction("Login", "Account");
        try
        {
            using var connection = db.Open();
            using var cmd = Db.Command(connection, "DELETE FROM Showtimes WHERE ShowtimeID=@id", ("@id", id));
            cmd.ExecuteNonQuery();
            TempData["Message"] = "Đã xóa suất chiếu.";
        }
        catch (SqlException) { TempData["Error"] = "Không thể xóa suất chiếu đã có vé đặt."; }
        return RedirectToAction(nameof(Index));
    }
}
