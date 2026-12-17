using System;
using System.Security.Cryptography;
using System.Text;

namespace DBSCU.Business
{
    /// <summary>
    /// Salted SHA-256 password hashing. The text is encoded as UTF-16LE so the
    /// result matches SQL Server's HASHBYTES('SHA2_256', @Salt + @Password) on NVARCHAR,
    /// which is how the seed users are created in 04_SeedUsers.sql.
    /// </summary>
    public static class PasswordHasher
    {
        public static byte[] Hash(string password, string salt)
        {
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.Unicode.GetBytes((salt ?? string.Empty) + (password ?? string.Empty)));
            }
        }

        /// <summary>Compares the hash in constant time to avoid leaking information through timing.</summary>
        public static bool Verify(string password, string salt, byte[] expectedHash)
        {
            if (expectedHash == null) return false;
            byte[] actual = Hash(password, salt);
            if (actual.Length != expectedHash.Length) return false;

            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
                diff |= actual[i] ^ expectedHash[i];
            return diff == 0;
        }

        /// <summary>Creates a random 16 character hexadecimal salt for a new user.</summary>
        public static string GenerateSalt()
        {
            var bytes = new byte[8];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
