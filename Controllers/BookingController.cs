using System.Text.Json;
using CinemaTix.Data;
using CinemaTix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CinemaTix.Controllers;

public class BookingController(Db db) : Controller
{
    private const string FutureShowtime = @"ShowtimeID=@id AND
        (ShowDate>CAST(GETDATE() AS date) OR
        (ShowDate=CAST(GETDATE() AS date) AND StartTime>CAST(GETDATE() AS time)))";

    private bool LoggedIn() => HttpContext.Session.GetInt32("UserID") != null;
    private bool Pending() => LoggedIn() && HttpContext.Session.GetInt32("ShowtimeID") != null &&
                              HttpContext.Session.GetString("SeatIDs") != null;

    private int[] SelectedSeats()
    {
        try { return JsonSerializer.Deserialize<int[]>(HttpContext.Session.GetString("SeatIDs") ?? "[]") ?? []; }
        catch (JsonException) { return []; }
    }

    private static decimal? FuturePrice(SqlConnection connection, int id, SqlTransaction? tran = null)
    {
        using var cmd = Db.Command(connection, tran,
            $"SELECT Price FROM Showtimes WHERE {FutureShowtime}", ("@id", id));
        var value = cmd.ExecuteScalar();
        return value == null ? null : Convert.ToDecimal(value);
    }

    private static bool SeatsAvailable(SqlConnection connection, int showtimeId, int[] seats,
        SqlTransaction? tran = null)
    {
        foreach (int seatId in seats)
        {
            using var cmd = Db.Command(connection, tran,
                @"SELECT COUNT(*) FROM Seats WHERE SeatID=@seat AND NOT EXISTS
                  (SELECT 1 FROM Tickets WHERE ShowtimeID=@show AND SeatID=@seat)",
                ("@seat", seatId), ("@show", showtimeId));
            if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) return false;
        }
        return true;
    }

    [HttpGet]
    public IActionResult Showtimes(int id)
    {
        var list = new List<Showtime>();
        using var connection = db.Open();
        using var cmd = Db.Command(connection,
            @"SELECT ShowtimeID,MovieID,ShowDate,StartTime,EndTime,Price FROM Showtimes
              WHERE MovieID=@id AND (ShowDate>CAST(GETDATE() AS date) OR
              (ShowDate=CAST(GETDATE() AS date) AND StartTime>CAST(GETDATE() AS time)))
              ORDER BY ShowDate,StartTime", ("@id", id));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Db.ReadShowtime(r));
        return View(list);
    }

    [HttpGet]
    public IActionResult Seats(int id)
    {
        if (!LoggedIn())
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Seats", new { id }) });
        var seats = new List<Seat>();
        var booked = new List<int>();
        using var connection = db.Open();
        if (FuturePrice(connection, id) == null) return NotFound();

        using (var cmd = Db.Command(connection,
            "SELECT SeatID,SeatName,SeatRow,SeatNumber FROM Seats ORDER BY SeatRow,SeatNumber"))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) seats.Add(new Seat
            {
                SeatID = r.GetInt32(0), SeatName = r.GetString(1),
                SeatRow = r.GetString(2), SeatNumber = r.GetInt32(3)
            });
        using (var cmd = Db.Command(connection, "SELECT SeatID FROM Tickets WHERE ShowtimeID=@id", ("@id", id)))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) booked.Add(r.GetInt32(0));

        ViewBag.ShowtimeID = id;
        ViewBag.BookedSeats = booked;
        return View(seats);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Seats(int showtimeId, int[] seatIds, string customerName, string phone)
    {
        if (!LoggedIn()) return RedirectToAction("Login", "Account");
        seatIds = (seatIds ?? []).Distinct().ToArray();
        if (seatIds.Length is 0 or > 40 || seatIds.Any(x => x <= 0) ||
            string.IsNullOrWhiteSpace(customerName) || customerName.Trim().Length > 100 ||
            string.IsNullOrWhiteSpace(phone) || phone.Trim().Length > 20)
        {
            TempData["Error"] = "Hãy chọn ghế và nhập họ tên, số điện thoại hợp lệ.";
            return RedirectToAction(nameof(Seats), new { id = showtimeId });
        }

        using var connection = db.Open();
        if (FuturePrice(connection, showtimeId) == null)
        {
            TempData["Error"] = "Suất chiếu đã bắt đầu hoặc không tồn tại.";
            return RedirectToAction("Index", "Home");
        }
        if (!SeatsAvailable(connection, showtimeId, seatIds))
        {
            TempData["Error"] = "Có ghế không hợp lệ hoặc đã được người khác đặt.";
            return RedirectToAction(nameof(Seats), new { id = showtimeId });
        }

        HttpContext.Session.SetInt32("ShowtimeID", showtimeId);
        HttpContext.Session.SetString("SeatIDs", JsonSerializer.Serialize(seatIds));
        HttpContext.Session.SetString("CustomerName", customerName.Trim());
        HttpContext.Session.SetString("Phone", phone.Trim());
        return RedirectToAction(nameof(Payment));
    }

    private bool LoadPayment()
    {
        int? showtimeId = HttpContext.Session.GetInt32("ShowtimeID");
        int[] seatIds = SelectedSeats();
        if (showtimeId == null || seatIds.Length == 0) return false;
        using var connection = db.Open();
        decimal? price = FuturePrice(connection, showtimeId.Value);
        if (price == null || !SeatsAvailable(connection, showtimeId.Value, seatIds)) return false;

        var names = new List<string>();
        foreach (int id in seatIds)
        {
            using var cmd = Db.Command(connection, "SELECT SeatName FROM Seats WHERE SeatID=@id", ("@id", id));
            if (cmd.ExecuteScalar() is not string name) return false;
            names.Add(name);
        }
        ViewBag.Price = price.Value;
        ViewBag.Total = price.Value * seatIds.Length;
        ViewBag.SeatNames = names;
        ViewBag.QR = "/images/payment-qr.jpg";
        ViewBag.CustomerName = HttpContext.Session.GetString("CustomerName");
        ViewBag.Phone = HttpContext.Session.GetString("Phone");
        return true;
    }

    [HttpGet]
    public IActionResult Payment()
    {
        if (!Pending()) return RedirectToAction("Index", "Home");
        if (LoadPayment()) return View();
        TempData["Error"] = "Suất chiếu hoặc ghế không còn hợp lệ. Vui lòng chọn lại.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Payment(bool confirmPayment)
    {
        if (!confirmPayment || !Pending()) return RedirectToAction("Index", "Home");
        int showtimeId = HttpContext.Session.GetInt32("ShowtimeID")!.Value;
        int userId = HttpContext.Session.GetInt32("UserID")!.Value;
        int[] seats = SelectedSeats();
        string name = HttpContext.Session.GetString("CustomerName") ?? "";
        string phone = HttpContext.Session.GetString("Phone") ?? "";
        if (seats.Length is 0 or > 40 || seats.Any(x => x <= 0) ||
            seats.Distinct().Count() != seats.Length || string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(phone)) return RedirectToAction("Index", "Home");

        using var connection = db.Open();
        using var tran = connection.BeginTransaction();
        try
        {
            decimal price = FuturePrice(connection, showtimeId, tran)
                ?? throw new InvalidOperationException("Suất chiếu đã bắt đầu hoặc không tồn tại.");
            if (price * seats.Length > 99_999_999m)
                throw new InvalidOperationException("Tổng tiền vượt mức hệ thống hỗ trợ.");
            if (!SeatsAvailable(connection, showtimeId, seats, tran))
                throw new InvalidOperationException("Một hoặc nhiều ghế vừa được người khác đặt.");

            using var booking = Db.Command(connection, tran,
                @"INSERT INTO Bookings (UserID,CustomerName,Phone,TotalAmount,PaymentMethod,PaymentStatus)
                  OUTPUT INSERTED.BookingID
                  VALUES (@u,@name,@phone,@total,N'Chuyển khoản',N'Đã thanh toán')",
                ("@u", userId), ("@name", name), ("@phone", phone), ("@total", price * seats.Length));
            int bookingId = Convert.ToInt32(booking.ExecuteScalar());
            foreach (int seatId in seats)
            {
                using var ticket = Db.Command(connection, tran,
                    "INSERT INTO Tickets (BookingID,ShowtimeID,SeatID,Price) VALUES (@b,@s,@seat,@price)",
                    ("@b", bookingId), ("@s", showtimeId), ("@seat", seatId), ("@price", price));
                ticket.ExecuteNonQuery();
            }
            tran.Commit();
            foreach (string key in new[] { "SeatIDs", "ShowtimeID", "CustomerName", "Phone" })
                HttpContext.Session.Remove(key);
            return RedirectToAction(nameof(Success), new { id = bookingId });
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            tran.Rollback();
            TempData["Error"] = ex is InvalidOperationException
                ? ex.Message : "Không thể đặt vé. Một hoặc nhiều ghế có thể đã được người khác đặt.";
            bool occupied = ex is SqlException sql && (sql.Number is 2601 or 2627) ||
                            ex is InvalidOperationException && ex.Message.Contains("ghế");
            if (occupied)
            {
                HttpContext.Session.Remove("SeatIDs");
                return RedirectToAction(nameof(Seats), new { id = showtimeId });
            }
            return ex is InvalidOperationException ? RedirectToAction("Index", "Home")
                                                  : RedirectToAction(nameof(Payment));
        }
    }

    [HttpGet]
    public IActionResult Success(int id)
    {
        int? userId = HttpContext.Session.GetInt32("UserID");
        if (userId == null) return RedirectToAction("Login", "Account");
        using var connection = db.Open();
        using var cmd = Db.Command(connection,
            @"SELECT BookingID,CustomerName,Phone,BookingDate,TotalAmount,PaymentMethod,PaymentStatus
              FROM Bookings WHERE BookingID=@id AND UserID=@user", ("@id", id), ("@user", userId));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return NotFound();
        return View(new Booking
        {
            BookingID = r.GetInt32(0), CustomerName = r.GetString(1), Phone = r.GetString(2),
            BookingDate = r.GetDateTime(3), TotalAmount = r.GetDecimal(4),
            PaymentMethod = r.GetString(5), PaymentStatus = r.GetString(6)
        });
    }
}
