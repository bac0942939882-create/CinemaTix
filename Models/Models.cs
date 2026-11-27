namespace CinemaTix.Models;

public class Booking
{
    public int? UserID { get; set; }
    public int BookingID { get; set; }
    public string CustomerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime BookingDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentMethod { get; set; } = "Chuyển khoản";
    public string PaymentStatus { get; set; } = "Chưa thanh toán";
}

public class Movie
{
    public int MovieID { get; set; }
    public string MovieName { get; set; } = "";
    public int Duration { get; set; }
    public string? Genre { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string? Status { get; set; }
    public string? Description { get; set; }
    public string? Image { get; set; }
}

public class Seat
{
    public int SeatID { get; set; }
    public string SeatName { get; set; } = "";
    public string SeatRow { get; set; } = "";
    public int SeatNumber { get; set; }
}

public class Showtime
{
    public int ShowtimeID { get; set; }
    public int MovieID { get; set; }
    public DateTime ShowDate { get; set; } = DateTime.Today;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public decimal Price { get; set; }
    public string? MovieName { get; set; }
}

public class Ticket
{
    public int TicketID { get; set; }
    public int BookingID { get; set; }
    public int ShowtimeID { get; set; }
    public int SeatID { get; set; }
    public decimal Price { get; set; }
}

public class User
{
    public int UserID { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string Role { get; set; } = "";
}
