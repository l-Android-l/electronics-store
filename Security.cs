using System;
using System.Security.Cryptography;
using System.Text;

namespace ElectroShop
{
    public static class Security
    {
        public static string NewSalt()
        {
            var bytes = new byte[12];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        public static string Hash(string password, string salt)
        {
            using (var sha = SHA256.Create())
            {
                var data = Encoding.UTF8.GetBytes((salt ?? "") + (password ?? ""));
                return Convert.ToBase64String(sha.ComputeHash(data));
            }
        }

        public static bool Verify(string password, string salt, string hash)
        {
            var h = Hash(password, salt);
            if (h.Length != (hash ?? "").Length) return false;
            int diff = 0;
            for (int i = 0; i < h.Length; i++) diff |= h[i] ^ hash[i];
            return diff == 0;
        }
    }
}
