using System.Security.Cryptography;

namespace CinemaTix.Data;

// Mã hóa một chiều mật khẩu bằng PBKDF2 (có salt riêng cho mỗi người dùng).
public static class PasswordHelper
{
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string savedPassword)
    {
        string[] parts = savedPassword.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" ||
            !int.TryParse(parts[1], out int iterations) || iterations != Iterations)
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            if (salt.Length != 16 || expected.Length != 32) return false;
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
