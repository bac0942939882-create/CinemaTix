using CinemaTix.Data;
using CinemaTix.Models;
using Microsoft.AspNetCore.Mvc;

namespace CinemaTix.Controllers;

public class HomeController(Db db) : Controller
{
    public IActionResult Index()
    {
        var movies = new List<Movie>();
        using var connection = db.Open();
        using var cmd = Db.Command(connection, $"SELECT {Db.MovieColumns} FROM Movies ORDER BY MovieID DESC");
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) movies.Add(Db.ReadMovie(reader));
        return View(movies);
    }

    public IActionResult Error() => View();
}
