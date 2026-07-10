using Shared;
using System;
using System.Linq;
using System.Security.Cryptography;

namespace TodoAppWPF.Services
{
    public class AuthResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public UserModel? User { get; set; }
    }

    public class AuthService
    {
        public static UserModel? CurrentUser { get; private set; }

        private const int SaltSize = 16;   
        private const int KeySize = 32;   
        private const int Iterations = 100_000;

        public AuthResult Register(string email, string password, string displayName = "")
        {
            email = (email ?? "").Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
                return new AuthResult { Success = false, ErrorMessage = "Enter an imvalid e-mail." };

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                return new AuthResult { Success = false, ErrorMessage = "The password must be least 6 character." };

            using var db = new AppDbContext();

            bool exists = db.Users.Any(u => u.Email == email);
            if (exists)
                return new AuthResult { Success = false, ErrorMessage = "Email is already taken" };

            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var hash = HashPassword(password, salt);

            var user = new UserModel
            {
                Email = email,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? email.Split('@')[0] : displayName,
                PasswordHash = Convert.ToBase64String(hash),
                PasswordSalt = Convert.ToBase64String(salt),
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            db.SaveChanges();

            CurrentUser = user;
            return new AuthResult { Success = true, User = user };
        }

        public AuthResult Login(string email, string password)
        {
            email = (email ?? "").Trim().ToLowerInvariant();

            using var db = new AppDbContext();
            var user = db.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
                return new AuthResult { Success = false, ErrorMessage = "The e-mail or password is wrong" };

            var salt = Convert.FromBase64String(user.PasswordSalt);
            var hash = HashPassword(password, salt);
            var storedHash = Convert.FromBase64String(user.PasswordHash);

            bool ok = hash.Length == storedHash.Length && CryptographicOperations.FixedTimeEquals(hash, storedHash);
            if (!ok)
                return new AuthResult { Success = false, ErrorMessage = "The e-mail or password is wrong" };

            CurrentUser = user;
            return new AuthResult { Success = true, User = user };
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        private static byte[] HashPassword(string password, byte[] salt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            return pbkdf2.GetBytes(KeySize);
        }
    }
}