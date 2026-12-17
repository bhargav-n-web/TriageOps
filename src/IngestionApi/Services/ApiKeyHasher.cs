using System.Security.Cryptography;
using System.Text;

namespace IngestionApi.Services
{
    public static class ApiKeyHasher
    {
        // Lowercase hex SHA-256. Fine for long random API keys (not for user passwords).
        public static string Hash(string key)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        public static bool Matches(string providedKey, string storedHash)
        {
            var a = Encoding.UTF8.GetBytes(Hash(providedKey));
            var b = Encoding.UTF8.GetBytes(storedHash.ToLowerInvariant());   // stored value is already a hash
            return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
