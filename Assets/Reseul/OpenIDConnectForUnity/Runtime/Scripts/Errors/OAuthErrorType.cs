// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

namespace Com.Reseul.UnityOIDC.Errors
{
    /// <summary>
    ///     Types of OAuth errors that can occur during authentication
    /// </summary>
    public enum OAuthErrorType
    {
        /// <summary>
        ///     Unknown or unclassified error
        /// </summary>
        Unknown = 0,

        /// <summary>
        ///     Network connectivity error (no internet, DNS failure, etc.)
        /// </summary>
        Network,

        /// <summary>
        ///     Request timed out
        /// </summary>
        Timeout,

        /// <summary>
        ///     Invalid OAuth configuration (missing client ID, invalid redirect URI, etc.)
        /// </summary>
        InvalidConfiguration,

        /// <summary>
        ///     Invalid authorization code or code has expired
        /// </summary>
        InvalidGrant,

        /// <summary>
        ///     Access token has expired
        /// </summary>
        TokenExpired,

        /// <summary>
        ///     Refresh token has expired or been revoked
        /// </summary>
        RefreshTokenExpired,

        /// <summary>
        ///     Invalid client credentials
        /// </summary>
        InvalidClient,

        /// <summary>
        ///     The requested scope is invalid or not authorized
        /// </summary>
        InvalidScope,

        /// <summary>
        ///     User denied authorization
        /// </summary>
        AccessDenied,

        /// <summary>
        ///     User cancelled the authentication flow
        /// </summary>
        UserCancelled,

        /// <summary>
        ///     State parameter mismatch (possible CSRF attack)
        /// </summary>
        StateMismatch,

        /// <summary>
        ///     Server returned an error response
        /// </summary>
        ServerError,

        /// <summary>
        ///     Failed to parse server response
        /// </summary>
        ParseError,

        /// <summary>
        ///     Token storage operation failed
        /// </summary>
        StorageError,

        /// <summary>
        ///     Component not initialized
        /// </summary>
        NotInitialized
    }
}