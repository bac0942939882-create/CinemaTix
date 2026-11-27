using CinemaTix.Data;
using CinemaTix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CinemaTix.Controllers;

public class AccountController(Db db) : Controller
{
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Register(User user)
    {
        user.Username = user.Username?.Trim() ?? "";
        if (user.Username.Length is 0 or > 50 || string.IsNullOrEmpty(user.Password) || user.Password.Length > 100)
        {
            ViewBag.Error = "Tên đăng nhập và mật khẩu không hợp lệ.";
            return View(user);
        }
        using var connection = db.Open();
        try
        {
            using var cmd = Db.Command(connection,
                "INSERT INTO Users (Username,Password,Role) VALUES (@u,@p,N'User')",
                ("@u", user.Username), ("@p", PasswordHelper.Hash(user.Password)));
            cmd.ExecuteNonQuery();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            ViewBag.Error = "Tên đăng nhập đã tồn tại.";
            return View(user);
        }
        TempData["Message"] = "Đăng ký thành công. Hãy đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Login(User user, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        string username = user.Username?.Trim() ?? "";
        if (username.Length == 0 || string.IsNullOrEmpty(user.Password))
            return LoginError(user, "Vui lòng nhập đầy đủ thông tin.");

        using var connection = db.Open();
        int id;
        string saved, role;
        using (var cmd = Db.Command(connection,
            "SELECT UserID,Password,Role FROM Users WHERE Username=@u", ("@u", username)))
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return LoginError(user, "Sai tên đăng nhập hoặc mật khẩu.");
            id = r.GetInt32(0);
            saved = r.GetString(1);
            role = r.GetString(2);
        }

        // Tài khoản SQL cũ: sau khi đăng nhập đúng, tự chuyển sang mật khẩu băm.
        bool legacy = !saved.StartsWith("PBKDF2$", StringComparison.Ordinal);
        bool valid = legacy ? saved == user.Password : PasswordHelper.Verify(user.Password, saved);
        if (!valid) return LoginError(user, "Sai tên đăng nhập hoặc mật khẩu.");
        if (legacy)
        {
            using var update = Db.Command(connection,
                "UPDATE Users SET Password=@p WHERE UserID=@id AND Password=@old",
                ("@p", PasswordHelper.Hash(user.Password)), ("@id", id), ("@old", saved));
            update.ExecuteNonQuery();
        }

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("UserID", id);
        HttpContext.Session.SetString("Username", username);
        HttpContext.Session.SetString("Role", role);
        if (role == "Admin") return RedirectToAction("Index", "Admin");
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    private IActionResult LoginError(User user, string message)
    {
        ViewBag.Error = message;
        return View("Login", user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }
}
