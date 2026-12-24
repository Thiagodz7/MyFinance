using System.Security.Cryptography;
using System.Text;

namespace MyFinance.API.Security
{
    public static class PersonalAccessTokenHasher
    {
        public static string CreateToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            var encoded = Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
            return PersonalAccessTokenDefaults.TokenPrefix + encoded;
        }

        public static string Hash(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
