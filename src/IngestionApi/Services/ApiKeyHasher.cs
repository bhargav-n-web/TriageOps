using System.Security.Cryptography;
using System.Text;

namespace IngestionApi.Services
{
    public static  class ApiKeyHasher
    {
        public static string Hash(string key)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
        public static bool Matches(string providedKey,string storedHash)
        {
            var a = Encoding.UTF8.GetBytes(Hash(providedKey));
            var b = Encoding.UTF8.GetBytes(Hash(storedHash));
            return CryptographicOperations.FixedTimeEquals(a, b);

        }
    }
}
