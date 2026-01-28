// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Threading.Tasks;
using Com.Reseul.UnityOIDC.OAuth;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Storage
{
    /// <summary>
    ///     Basic token storage implementation using Unity's PlayerPrefs
    ///     Note: PlayerPrefs is not encrypted and should only be used for development/testing
    ///     For production, use SecureTokenStorage or implement platform-specific secure storage
    /// </summary>
    public class PlayerPrefsTokenStorage : ITokenStorage
    {
        private const string TokenKey = "UnityOIDC_Token";

        /// <summary>
        ///     The key used for storing the token in PlayerPrefs
        /// </summary>
        public string StorageKey { get; } = TokenKey;

        /// <summary>
        ///     Create a new PlayerPrefsTokenStorage with default key
        /// </summary>
        public PlayerPrefsTokenStorage()
        {
        }

        /// <summary>
        ///     Create a new PlayerPrefsTokenStorage with custom key
        /// </summary>
        /// <param name="customKey">Custom key for storing the token</param>
        public PlayerPrefsTokenStorage(string customKey)
        {
            StorageKey = customKey;
        }

        /// <inheritdoc />
        public Task<bool> SaveTokenAsync(OAuthTokenResponse token)
        {
            try
            {
                if (token == null)
                {
                    Debug.LogWarning("PlayerPrefsTokenStorage: Cannot save null token");
                    return Task.FromResult(false);
                }

                var json = JsonUtility.ToJson(token);
                PlayerPrefs.SetString(StorageKey, json);
                PlayerPrefs.Save();

                Debug.Log("PlayerPrefsTokenStorage: Token saved successfully");
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"PlayerPrefsTokenStorage: Failed to save token - {ex.Message}");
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
                    Debug.Log("PlayerPrefsTokenStorage: No stored token found");
                    return Task.FromResult<OAuthTokenResponse>(null);
                }

                var json = PlayerPrefs.GetString(StorageKey);
                if (string.IsNullOrEmpty(json))
                {
                    Debug.Log("PlayerPrefsTokenStorage: Stored token is empty");
                    return Task.FromResult<OAuthTokenResponse>(null);
                }

                var token = JsonUtility.FromJson<OAuthTokenResponse>(json);
                Debug.Log("PlayerPrefsTokenStorage: Token loaded successfully");
                return Task.FromResult(token);
            }
            catch (Exception ex)
            {
                Debug.LogError($"PlayerPrefsTokenStorage: Failed to load token - {ex.Message}");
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
                    Debug.Log("PlayerPrefsTokenStorage: Token cleared successfully");
                }

                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                Debug.LogError($"PlayerPrefsTokenStorage: Failed to clear token - {ex.Message}");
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
    }
}