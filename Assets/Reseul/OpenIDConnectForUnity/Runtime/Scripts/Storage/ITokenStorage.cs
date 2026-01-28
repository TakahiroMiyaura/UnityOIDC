// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System.Threading.Tasks;
using Com.Reseul.UnityOIDC.OAuth;

namespace Com.Reseul.UnityOIDC.Storage
{
    /// <summary>
    ///     Interface for token storage implementations
    ///     Allows for different storage backends (PlayerPrefs, Keychain, EncryptedSharedPreferences, etc.)
    /// </summary>
    public interface ITokenStorage
    {
        /// <summary>
        ///     Save token response to storage
        /// </summary>
        /// <param name="token">Token response to save</param>
        /// <returns>True if save was successful</returns>
        Task<bool> SaveTokenAsync(OAuthTokenResponse token);

        /// <summary>
        ///     Load token response from storage
        /// </summary>
        /// <returns>Token response or null if not found</returns>
        Task<OAuthTokenResponse> LoadTokenAsync();

        /// <summary>
        ///     Clear stored token
        /// </summary>
        /// <returns>True if clear was successful</returns>
        Task<bool> ClearTokenAsync();

        /// <summary>
        ///     Check if a token is stored
        /// </summary>
        /// <returns>True if a token exists in storage</returns>
        Task<bool> HasTokenAsync();
    }
}