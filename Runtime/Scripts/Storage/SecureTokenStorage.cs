// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Com.Reseul.UnityOIDC.OAuth;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Storage
{
    /// <summary>
    ///     Secure token storage implementation using AES encryption
    ///     Encrypts token data before storing in PlayerPrefs
    /// </summary>
    public class SecureTokenStorage : ITokenStorage
    {
        private const string TokenKey = "UnityOIDC_SecureToken";
        private const string SaltKey = "UnityOIDC_Salt";
        private const int KeySize = 256;
        private const int BlockSize = 128;
        private const int Iterations = 10000;

        private readonly byte[] _encryptionKey;

        /// <summary>
        ///     Create a new SecureTokenStorage with auto-generated device-specific key
        /// </summary>
        public SecureTokenStorage() : this(GenerateDeviceKey())
        {
        }

        /// <summary>
        ///     Create a new SecureTokenStorage with a custom encryption key
        /// </summary>
        /// <param name="encryptionKey">Custom encryption key (will be derived using PBKDF2)</param>
        public SecureTokenStorage(string encryptionKey)
        {
            if (string.IsNullOrEmpty(encryptionKey))
            {
                throw new ArgumentException("Encryption key cannot be null or empty", nameof(encryptionKey));
            }

            _encryptionKey = DeriveKey(encryptionKey, GetOrCreateSalt());
        }

        /// <summary>
        ///     The key used for storing the encrypted token in PlayerPrefs
        /// </summary>
        public string StorageKey { get; } = TokenKey;

        /// <inheritdoc />
        public Task<bool> SaveTokenAsync(OAuthTokenResponse token)
        {
            try
            {
                if (token == null)
                {
                    Debug.LogWarning("SecureTokenStorage: Cannot save null token");
                    return Task.FromResult(false);
                }

                var json = JsonUtility.ToJson(token);
                var encryptedData = Encrypt(json);
                var base64Data = Convert.ToBase64String(encryptedData);

                PlayerPrefs.SetString(StorageKey, base64Data);
                PlayerPrefs.Save();

                // Verify the save was successful
                var verifyData = PlayerPrefs.GetString(StorageKey, "");
                if (string.IsNullOrEmpty(verifyData))
                {
                    Debug.LogError("SecureTokenStorage: PlayerPrefs verification failed - data not saved");
                    return Task.FromResult(false);
                }

                Debug.Log("SecureTokenStorage: Token saved securely");
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SecureTokenStorage: Failed to save token - {ex.Message}");
                return Task.FromResult(false);
            }
        }

        /// <inheritdoc />
        public Task<OAuthTokenResponse> LoadTokenAsync()
        {
            try
            {
                if (!PlayerPrefs.HasKey(StorageKey))
                {
                    Debug.Log("SecureTokenStorage: No stored token found");
                    return Task.FromResult<OAuthTokenResponse>(null);
                }

                var base64Data = PlayerPrefs.GetString(StorageKey);

                if (string.IsNullOrEmpty(base64Data))
                {
                    Debug.Log("SecureTokenStorage: Stored token is empty");
                    return Task.FromResult<OAuthTokenResponse>(null);
                }

                var encryptedData = Convert.FromBase64String(base64Data);
                var json = Decrypt(encryptedData);

                if (string.IsNullOrEmpty(json))
                {
                    Debug.LogWarning("SecureTokenStorage: Failed to decrypt token");
                    return Task.FromResult<OAuthTokenResponse>(null);
                }

                var token = JsonUtility.FromJson<OAuthTokenResponse>(json);
                Debug.Log("SecureTokenStorage: Token loaded securely");
                return Task.FromResult(token);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SecureTokenStorage: Failed to load token - {ex.Message}");
                // Clear corrupted data
                PlayerPrefs.DeleteKey(StorageKey);
                return Task.FromResult<OAuthTokenResponse>(null);
            }
        }

        /// <inheritdoc />
        public Task<bool> ClearTokenAsync()
        {
            try
            {
                if (PlayerPrefs.HasKey(StorageKey))
                {
                    PlayerPrefs.DeleteKey(StorageKey);
                    PlayerPrefs.Save();
                    Debug.Log("SecureTokenStorage: Token cleared successfully");
                }

                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"SecureTokenStorage: Failed to clear token - {ex.Message}");
                return Task.FromResult(false);
            }
        }

        /// <inheritdoc />
        public Task<bool> HasTokenAsync()
        {
            var hasToken = PlayerPrefs.HasKey(StorageKey) &&
                           !string.IsNullOrEmpty(PlayerPrefs.GetString(StorageKey));
            return Task.FromResult(hasToken);
        }

        /// <summary>
        ///     Generate a device-specific encryption key
        /// </summary>
        private static string GenerateDeviceKey()
        {
            // Combine multiple device identifiers for a unique key
            var deviceId = SystemInfo.deviceUniqueIdentifier;
            var deviceModel = SystemInfo.deviceModel;
            var graphicsDeviceId = SystemInfo.graphicsDeviceID.ToString();

            return $"{deviceId}_{deviceModel}_{graphicsDeviceId}";
        }

        /// <summary>
        ///     Get or create a random salt for key derivation
        /// </summary>
        private static byte[] GetOrCreateSalt()
        {
            if (PlayerPrefs.HasKey(SaltKey))
            {
                var saltBase64 = PlayerPrefs.GetString(SaltKey);
                return Convert.FromBase64String(saltBase64);
            }

            // Generate new random salt
            var salt = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            PlayerPrefs.SetString(SaltKey, Convert.ToBase64String(salt));
            PlayerPrefs.Save();

            return salt;
        }

        /// <summary>
        ///     Derive encryption key using PBKDF2
        /// </summary>
        private static byte[] DeriveKey(string password, byte[] salt)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(KeySize / 8);
            }
        }

        /// <summary>
        ///     Encrypt plaintext using AES
        /// </summary>
        private byte[] Encrypt(string plaintext)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = KeySize;
                aes.BlockSize = BlockSize;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = _encryptionKey;
                aes.GenerateIV();

                using (var encryptor = aes.CreateEncryptor())
                using (var ms = new MemoryStream())
                {
                    // Write IV first
                    ms.Write(aes.IV, 0, aes.IV.Length);

                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs, Encoding.UTF8))
                    {
                        sw.Write(plaintext);
                    }

                    return ms.ToArray();
                }
            }
        }

        /// <summary>
        ///     Decrypt ciphertext using AES
        /// </summary>
        private string Decrypt(byte[] ciphertext)
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = KeySize;
                aes.BlockSize = BlockSize;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = _encryptionKey;

                // Extract IV from the beginning
                var iv = new byte[BlockSize / 8];
                Array.Copy(ciphertext, 0, iv, 0, iv.Length);
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                using (var ms = new MemoryStream(ciphertext, iv.Length, ciphertext.Length - iv.Length))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }
    }
}
