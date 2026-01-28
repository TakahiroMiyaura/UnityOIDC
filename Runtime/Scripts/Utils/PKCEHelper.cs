// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Utils
{
    /// <summary>
    ///     Helper class for PKCE (Proof Key for Code Exchange) implementation
    ///     Provides secure code verifier and challenge generation for OAuth2
    /// </summary>
    public static class PKCEHelper
    {
        private const int CodeVerifierMinLength = 43;
        private const int CodeVerifierMaxLength = 128;

        /// <summary>
        ///     Generate PKCE code verifier and challenge pair
        /// </summary>
        /// <returns>PKCE data with verifier and challenge</returns>
        public static PKCEData GeneratePKCE()
        {
            try
            {
                var codeVerifier = GenerateCodeVerifier();
                var codeChallenge = GenerateCodeChallenge(codeVerifier);

                return new PKCEData
                {
                    CodeVerifier = codeVerifier,
                    CodeChallenge = codeChallenge,
                    CodeChallengeMethod = "S256"
                };
            }
            catch (Exception ex)
            {
                Debug.LogError($"PKCEHelper: Failed to generate PKCE data - {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Generate a cryptographically secure code verifier
        /// </summary>
        /// <returns>Base64URL encoded code verifier</returns>
        public static string GenerateCodeVerifier()
        {
            // Generate 32 random bytes (256 bits) for high entropy
            var randomBytes = new byte[32];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            // Convert to base64url encoding
            var codeVerifier = Base64UrlEncode(randomBytes);

            // Ensure the verifier meets length requirements
            if (codeVerifier.Length < CodeVerifierMinLength)
            {
                // Pad with additional random characters if needed
                var additionalBytes = new byte[CodeVerifierMinLength - codeVerifier.Length];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(additionalBytes);
                }

                codeVerifier += Base64UrlEncode(additionalBytes);
            }

            // Truncate if too long
            if (codeVerifier.Length > CodeVerifierMaxLength)
            {
                codeVerifier = codeVerifier.Substring(0, CodeVerifierMaxLength);
            }

            Debug.Log($"PKCEHelper: Generated code verifier of length {codeVerifier.Length}");
            return codeVerifier;
        }

        /// <summary>
        ///     Generate code challenge from verifier using SHA256
        /// </summary>
        /// <param name="codeVerifier">The code verifier</param>
        /// <returns>Base64URL encoded SHA256 hash of the verifier</returns>
        public static string GenerateCodeChallenge(string codeVerifier)
        {
            if (string.IsNullOrEmpty(codeVerifier))
            {
                throw new ArgumentException("Code verifier cannot be null or empty", nameof(codeVerifier));
            }

            try
            {
                // Convert verifier to bytes
                var verifierBytes = Encoding.UTF8.GetBytes(codeVerifier);

                // Compute SHA256 hash
                byte[] challengeBytes;
                using (var sha256 = SHA256.Create())
                {
                    challengeBytes = sha256.ComputeHash(verifierBytes);
                }

                // Encode as base64url
                var codeChallenge = Base64UrlEncode(challengeBytes);

                Debug.Log($"PKCEHelper: Generated code challenge of length {codeChallenge.Length}");
                return codeChallenge;
            }
            catch (Exception ex)
            {
                Debug.LogError($"PKCEHelper: Failed to generate code challenge - {ex.Message}");
                throw;
            }
        }

        /// <summary>
        ///     Encode bytes as Base64URL (RFC 4648)
        /// </summary>
        /// <param name="bytes">Bytes to encode</param>
        /// <returns>Base64URL encoded string</returns>
        public static string Base64UrlEncode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            // Standard base64 encoding
            var base64 = Convert.ToBase64String(bytes);

            // Convert to base64url by replacing characters and removing padding
            return base64
                .Replace('+', '-') // Replace + with -
                .Replace('/', '_') // Replace / with _
                .TrimEnd('='); // Remove padding
        }

        /// <summary>
        ///     Decode Base64URL string to bytes
        /// </summary>
        /// <param name="base64Url">Base64URL encoded string</param>
        /// <returns>Decoded bytes</returns>
        public static byte[] Base64UrlDecode(string base64Url)
        {
            if (string.IsNullOrEmpty(base64Url))
            {
                return new byte[0];
            }

            // Convert back to standard base64
            var base64 = base64Url
                .Replace('-', '+') // Replace - with +
                .Replace('_', '/'); // Replace _ with /

            // Add padding if needed
            switch (base64.Length % 4)
            {
                case 2:
                    base64 += "==";
                    break;
                case 3:
                    base64 += "=";
                    break;
            }

            return Convert.FromBase64String(base64);
        }

        /// <summary>
        ///     Validate PKCE data
        /// </summary>
        /// <param name="pkceData">PKCE data to validate</param>
        /// <returns>True if valid, false otherwise</returns>
        public static bool ValidatePKCE(PKCEData pkceData)
        {
            if (pkceData == null)
                return false;

            if (string.IsNullOrEmpty(pkceData.CodeVerifier) ||
                string.IsNullOrEmpty(pkceData.CodeChallenge))
                return false;

            if (pkceData.CodeVerifier.Length < CodeVerifierMinLength ||
                pkceData.CodeVerifier.Length > CodeVerifierMaxLength)
                return false;

            // Verify that the challenge matches the verifier
            try
            {
                var expectedChallenge = GenerateCodeChallenge(pkceData.CodeVerifier);
                return expectedChallenge == pkceData.CodeChallenge;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        ///     Generate a secure random state parameter
        /// </summary>
        /// <returns>Random state string</returns>
        public static string GenerateState()
        {
            var randomBytes = new byte[16]; // 128 bits
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            return Base64UrlEncode(randomBytes);
        }

        /// <summary>
        ///     PKCE data containing verifier and challenge
        /// </summary>
        [Serializable]
        public class PKCEData
        {
            public string CodeVerifier { get; set; }
            public string CodeChallenge { get; set; }
            public string CodeChallengeMethod { get; set; } = "S256";

            public override string ToString()
            {
                return
                    $"PKCE[Verifier={CodeVerifier?.Substring(0, Math.Min(10, CodeVerifier?.Length ?? 0))}..., Challenge={CodeChallenge?.Substring(0, Math.Min(10, CodeChallenge?.Length ?? 0))}...]";
            }
        }
    }
}