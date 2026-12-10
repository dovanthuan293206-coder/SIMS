using System.Security.Cryptography;
using SIMS.Interfaces;

namespace SIMS.Security
{
    /// <summary>
    /// PBKDF2-HMAC-SHA256 with a random 16-byte salt. Stored in ONE column as
    /// "PBKDF2$iterations$saltBase64$hashBase64", so the Users table needs no extra Salt column.
    /// </summary>
    public sealed class PasswordHasher : IPasswordHasher
    {
        private const string Prefix = "PBKDF2";
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;

        public string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var key = Derive(password, salt, Iterations);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        }

        public bool Verify(string password, string storedHash)
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4 || parts[0] != Prefix || !int.TryParse(parts[1], out var iterations) || iterations <= 0)
            {
                return false; // not a hash created by this application (e.g. an old plain-text password)
            }

            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                var actual = Derive(password, salt, iterations);
                return CryptographicOperations.FixedTimeEquals(expected, actual); // constant-time compare
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static byte[] Derive(string password, byte[] salt, int iterations) =>
            Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeySize);
    }
}
