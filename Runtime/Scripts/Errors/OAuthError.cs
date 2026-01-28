// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;

namespace Com.Reseul.UnityOIDC.Errors
{
    /// <summary>
    ///     Represents an OAuth error with detailed information
    /// </summary>
    [Serializable]
    public class OAuthError
    {
        /// <summary>
        ///     Create a new OAuthError
        /// </summary>
        public OAuthError(OAuthErrorType type, string message, string errorCode = null, Exception innerException = null)
        {
            Type = type;
            Message = message;
            ErrorCode = errorCode;
            InnerException = innerException;
            Timestamp = DateTime.UtcNow;
        }

        /// <summary>
        ///     The type/category of the error
        /// </summary>
        public OAuthErrorType Type { get; }

        /// <summary>
        ///     Human-readable error message
        /// </summary>
        public string Message { get; }

        /// <summary>
        ///     OAuth error code from the server (e.g., "invalid_grant", "access_denied")
        /// </summary>
        public string ErrorCode { get; }

        /// <summary>
        ///     The underlying exception if any
        /// </summary>
        public Exception InnerException { get; }

        /// <summary>
        ///     When the error occurred
        /// </summary>
        public DateTime Timestamp { get; }

        /// <summary>
        ///     Whether this error can potentially be recovered from by retrying
        /// </summary>
        public bool IsRecoverable => Type switch
        {
            OAuthErrorType.Network => true,
            OAuthErrorType.Timeout => true,
            OAuthErrorType.ServerError => true,
            OAuthErrorType.TokenExpired => true, // Can be recovered with refresh
            _ => false
        };

        /// <summary>
        ///     Whether this error requires user interaction to resolve
        /// </summary>
        public bool RequiresUserAction => Type switch
        {
            OAuthErrorType.AccessDenied => true,
            OAuthErrorType.UserCancelled => true,
            OAuthErrorType.RefreshTokenExpired => true, // User needs to re-authenticate
            OAuthErrorType.InvalidScope => true,
            OAuthErrorType.InvalidClient => true,
            OAuthErrorType.InvalidConfiguration => true,
            _ => false
        };

        /// <summary>
        ///     Get a suggested action for this error
        /// </summary>
        public string SuggestedAction => Type switch
        {
            OAuthErrorType.Network => "Check your internet connection and try again.",
            OAuthErrorType.Timeout => "The request timed out. Please try again.",
            OAuthErrorType.InvalidConfiguration => "Check your OAuth configuration settings.",
            OAuthErrorType.InvalidGrant => "The authorization code has expired. Please try authenticating again.",
            OAuthErrorType.TokenExpired => "Your session has expired. Attempting to refresh...",
            OAuthErrorType.RefreshTokenExpired => "Your session has expired. Please sign in again.",
            OAuthErrorType.InvalidClient => "Invalid client configuration. Contact the administrator.",
            OAuthErrorType.InvalidScope => "The requested permissions are not available.",
            OAuthErrorType.AccessDenied => "Access was denied. Please grant the required permissions.",
            OAuthErrorType.UserCancelled => "Authentication was cancelled.",
            OAuthErrorType.StateMismatch => "Security validation failed. Please try again.",
            OAuthErrorType.ServerError => "The server encountered an error. Please try again later.",
            OAuthErrorType.ParseError => "Failed to process the server response.",
            OAuthErrorType.StorageError => "Failed to save or load authentication data.",
            OAuthErrorType.NotInitialized => "The authentication system is not initialized.",
            _ => "An unexpected error occurred."
        };

        public override string ToString()
        {
            var result = $"[{Type}] {Message}";
            if (!string.IsNullOrEmpty(ErrorCode))
            {
                result += $" (Code: {ErrorCode})";
            }

            return result;
        }

        #region Factory Methods

        /// <summary>
        ///     Create an error from an OAuth error code
        /// </summary>
        public static OAuthError FromOAuthErrorCode(string errorCode, string errorDescription = null)
        {
            var type = ParseOAuthErrorCode(errorCode);
            var message = string.IsNullOrEmpty(errorDescription)
                ? GetDefaultMessage(type)
                : errorDescription;

            return new OAuthError(type, message, errorCode);
        }

        /// <summary>
        ///     Create a network error
        /// </summary>
        public static OAuthError NetworkError(string message, Exception ex = null)
        {
            return new OAuthError(OAuthErrorType.Network, message, null, ex);
        }

        /// <summary>
        ///     Create a timeout error
        /// </summary>
        public static OAuthError TimeoutError(string message = "The request timed out")
        {
            return new OAuthError(OAuthErrorType.Timeout, message);
        }

        /// <summary>
        ///     Create a configuration error
        /// </summary>
        public static OAuthError ConfigurationError(string message)
        {
            return new OAuthError(OAuthErrorType.InvalidConfiguration, message);
        }

        /// <summary>
        ///     Create a token expired error
        /// </summary>
        public static OAuthError TokenExpiredError()
        {
            return new OAuthError(OAuthErrorType.TokenExpired, "The access token has expired");
        }

        /// <summary>
        ///     Create a refresh token expired error
        /// </summary>
        public static OAuthError RefreshTokenExpiredError()
        {
            return new OAuthError(OAuthErrorType.RefreshTokenExpired,
                "The refresh token has expired. Please sign in again.");
        }

        /// <summary>
        ///     Create a state mismatch error
        /// </summary>
        public static OAuthError StateMismatchError()
        {
            return new OAuthError(OAuthErrorType.StateMismatch,
                "Security validation failed - state parameter mismatch");
        }

        /// <summary>
        ///     Create a user cancelled error
        /// </summary>
        public static OAuthError UserCancelledError()
        {
            return new OAuthError(OAuthErrorType.UserCancelled, "Authentication was cancelled by the user");
        }

        /// <summary>
        ///     Create a storage error
        /// </summary>
        public static OAuthError StorageError(string message, Exception ex = null)
        {
            return new OAuthError(OAuthErrorType.StorageError, message, null, ex);
        }

        /// <summary>
        ///     Create a not initialized error
        /// </summary>
        public static OAuthError NotInitializedError(string component = "OAuthAuthManager")
        {
            return new OAuthError(OAuthErrorType.NotInitialized, $"{component} is not initialized");
        }

        /// <summary>
        ///     Create a parse error
        /// </summary>
        public static OAuthError ParseError(string message, Exception ex = null)
        {
            return new OAuthError(OAuthErrorType.ParseError, message, null, ex);
        }

        /// <summary>
        ///     Create an unknown error
        /// </summary>
        public static OAuthError UnknownError(string message, Exception ex = null)
        {
            return new OAuthError(OAuthErrorType.Unknown, message, null, ex);
        }

        private static OAuthErrorType ParseOAuthErrorCode(string errorCode)
        {
            return errorCode?.ToLowerInvariant() switch
            {
                "invalid_grant" => OAuthErrorType.InvalidGrant,
                "invalid_client" => OAuthErrorType.InvalidClient,
                "invalid_scope" => OAuthErrorType.InvalidScope,
                "access_denied" => OAuthErrorType.AccessDenied,
                "unauthorized_client" => OAuthErrorType.InvalidClient,
                "unsupported_grant_type" => OAuthErrorType.InvalidConfiguration,
                "invalid_request" => OAuthErrorType.InvalidConfiguration,
                "server_error" => OAuthErrorType.ServerError,
                "temporarily_unavailable" => OAuthErrorType.ServerError,
                "interaction_required" => OAuthErrorType.AccessDenied,
                "login_required" => OAuthErrorType.RefreshTokenExpired,
                "consent_required" => OAuthErrorType.AccessDenied,
                _ => OAuthErrorType.Unknown
            };
        }

        private static string GetDefaultMessage(OAuthErrorType type)
        {
            return type switch
            {
                OAuthErrorType.InvalidGrant => "The authorization code is invalid or has expired",
                OAuthErrorType.InvalidClient => "Invalid client credentials",
                OAuthErrorType.InvalidScope => "The requested scope is invalid",
                OAuthErrorType.AccessDenied => "Access was denied",
                OAuthErrorType.ServerError => "The server encountered an error",
                _ => "An error occurred during authentication"
            };
        }

        #endregion
    }
}