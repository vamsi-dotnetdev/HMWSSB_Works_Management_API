using System.Security.Cryptography;

namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>
    /// Salted PBKDF2-SHA256 password hashing (same as the MDMS API).
    /// Stored format:  pbkdf2$&lt;iterations&gt;$&lt;base64 salt&gt;$&lt;base64 hash&gt;
    /// The seed users in db/03_seed_data.sql are stored in this format.
    /// </summary>
    public static class PasswordHasher
    {
        private const string Prefix = "pbkdf2";
        private const int Iterations = 210_000;
        private const int SaltBytes = 16;
        private const int HashBytes = 32;

        public static string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltBytes);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Verify(string? stored, string? password)
        {
            if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(password))
                return false;
            if (!stored.StartsWith(Prefix + "$", StringComparison.Ordinal))
                return false;

            var parts = stored.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations))
                return false;
            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>Password policy (same rules the Change password dialog shows).</summary>
        /// <summary>No password rules - any non-empty password is accepted.</summary>
        public static string? PolicyError(string? password)
        {
            if (string.IsNullOrEmpty(password)) return "Enter a password.";
            return null;
        }
    }
}
