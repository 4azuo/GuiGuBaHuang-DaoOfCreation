using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace MOD_rLvJjS.Helper
{
    /// <summary>
    /// The supporter key checked by Dao of Creation itself, with its own public key (ModMain.LICENSE_PUBLIC_KEY), not only by
    /// ModLib: ModLib is open source, a ModLib built with an IsUnlocked that always answers true would unlock the mod; to go
    /// around this check the DLL of Dao of Creation itself must be changed. Same format as ModLib LicenseHelper:
    /// "&lt;payload&gt;.&lt;signature&gt;" (base64url), RSASSA-PKCS1-v1_5 SHA-256 of the ASCII payload part, RSA-2048,
    /// exponent 65537; payload JSON {"m": mod id, "exp": unix seconds (0: never), ...}. BigInteger only (no crypto provider
    /// of the runtime). Pure: no game type (unit tests).
    /// </summary>
    public static class DocLicense
    {
        //DER of the DigestInfo of SHA-256 (RFC 8017 9.2 note 1)
        private static readonly byte[] SHA256_PREFIX = { 0x30, 0x31, 0x30, 0x0d, 0x06, 0x09, 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x02, 0x01, 0x05, 0x00, 0x04, 0x20 };

        public static byte[] FromBase64Url(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
                case 1: throw new FormatException("bad base64url length");
            }
            return Convert.FromBase64String(s);
        }

        private static BigInteger Unsigned(byte[] be)
        {
            var le = new byte[be.Length + 1];
            for (var i = 0; i < be.Length; i++) le[i] = be[be.Length - 1 - i];
            return new BigInteger(le);
        }

        /// <summary>RSASSA-PKCS1-v1_5 SHA-256 signature check (RFC 8017 8.2.2), exponent 65537.</summary>
        public static bool VerifySignature(byte[] data, byte[] signature, byte[] modulus)
        {
            var k = modulus.SkipWhile(b => b == 0).Count();
            if (k < 256 || signature.Length != k) return false;
            var n = Unsigned(modulus);
            var s = Unsigned(signature);
            if (s >= n) return false;
            var le = BigInteger.ModPow(s, 65537, n).ToByteArray();
            var len = le.Length;
            while (len > 0 && le[len - 1] == 0) len--;
            if (len > k) return false;
            var em = new byte[k];
            for (var i = 0; i < len; i++) em[k - 1 - i] = le[i];
            byte[] hash;
            using (var sha = SHA256.Create()) hash = sha.ComputeHash(data);
            var t = SHA256_PREFIX.Concat(hash).ToArray();
            var expected = new byte[k];
            expected[1] = 0x01;
            for (var i = 2; i < k - t.Length - 1; i++) expected[i] = 0xff;
            Array.Copy(t, 0, expected, k - t.Length, t.Length);
            var diff = 0;
            for (var i = 0; i < k; i++) diff |= em[i] ^ expected[i];
            return diff == 0;
        }

        /// <summary>
        /// The time a key is checked against: the clock, or the latest time seen when later (the text of the time file of
        /// ModLib LicenseHelper, unix seconds next to the key): a clock set back does not bring an ended key back.
        /// </summary>
        public static DateTime EffectiveNow(DateTime utcNow, string timeFileText)
        {
            if (long.TryParse((timeFileText ?? string.Empty).Trim(), out var sec) && sec > 0)
            {
                var seen = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sec);
                if (seen > utcNow) return seen;
            }
            return utcNow;
        }

        /// <summary>
        /// The key is signed by the author of the mod, for this mod, and not ended at <paramref name="utcNow"/> (nor at its
        /// issue time, when the clock is earlier). Spaces, line
        /// breaks and quotes of a pasted key are ignored. Never throws.
        /// </summary>
        public static bool IsValid(string key, string modId, string publicKey, DateTime utcNow)
        {
            try
            {
                key = new string((key ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '"' && c != '\'').ToArray());
                var parts = key.Split('.');
                if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0) return false;
                if (!VerifySignature(Encoding.ASCII.GetBytes(parts[0]), FromBase64Url(parts[1]), FromBase64Url(publicKey))) return false;
                var payload = JObject.Parse(Encoding.UTF8.GetString(FromBase64Url(parts[0])));
                if (!string.Equals((string)payload["m"], modId, StringComparison.OrdinalIgnoreCase)) return false;
                var exp = (long?)payload["exp"] ?? 0;
                // never earlier than the issue of the key (a clock set back before it)
                var iat = (long?)payload["iat"] ?? 0;
                var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                var now = iat > 0 && epoch.AddSeconds(iat) > utcNow ? epoch.AddSeconds(iat) : utcNow;
                return exp <= 0 || epoch.AddSeconds(exp) > now;
            }
            catch
            {
                return false;
            }
        }
    }
}
