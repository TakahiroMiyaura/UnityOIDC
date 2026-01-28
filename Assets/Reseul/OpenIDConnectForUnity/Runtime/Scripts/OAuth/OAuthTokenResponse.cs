// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;

namespace Com.Reseul.UnityOIDC.OAuth
{
    /// <summary>
    ///     Represents OAuth2 token response from the authorization server
    /// </summary>
    [Serializable]
    public class OAuthTokenResponse
    {
        /// <summary>
        ///     The access token issued by the authorization server
        /// </summary>
        public string access_token;

        /// <summary>
        ///     The error code if the token request failed
        /// </summary>
        public string error;

        /// <summary>
        ///     A human-readable description of the error
        /// </summary>
        public string error_description;

        /// <summary>
        ///     A URI identifying the error documentation
        /// </summary>
        public string error_uri;

        /// <summary>
        ///     The lifetime in seconds of the access token
        /// </summary>
        public int expires_in;

        /// <summary>
        ///     The ID token for OpenID Connect authentication
        /// </summary>
        public string id_token;

        /// <summary>
        ///     The refresh token used to obtain new access tokens
        /// </summary>
        public string refresh_token;

        /// <summary>
        ///     The scopes granted by the authorization server
        /// </summary>
        public string scope;

        /// <summary>
        ///     The type of token issued (typically "Bearer")
        /// </summary>
        public string token_type = "Bearer";

        /// <summary>
        ///     Timestamp when the token was received (stored as ticks for serialization)
        /// </summary>
        public long received_at_ticks;

        /// <summary>
        ///     Get or set the time when this token was received
        /// </summary>
        public DateTime ReceivedAt
        {
            get => received_at_ticks > 0 ? new DateTime(received_at_ticks, DateTimeKind.Utc) : DateTime.UtcNow;
            set => received_at_ticks = value.Ticks;
        }

        /// <summary>
        ///     Check if the response contains an error
        /// </summary>
        public bool HasError => !string.IsNullOrEmpty(error);

        /// <summary>
        ///     Check if the response is successful
        /// </summary>
        public bool IsSuccess => !HasError && !string.IsNullOrEmpty(access_token);

        /// <summary>
        ///     Get the expiration time (calculated from ReceivedAt + expires_in)
        /// </summary>
        public DateTime ExpiresOn => ReceivedAt.AddSeconds(expires_in);

        /// <summary>
        ///     Mark the token as received at the current time
        /// </summary>
        public void MarkAsReceived()
        {
            ReceivedAt = DateTime.UtcNow;
        }

        /// <summary>
        ///     Get the granted scopes as an array
        /// </summary>
        public string[] GetScopes()
        {
            if (string.IsNullOrEmpty(scope))
                return new string[0];

            return scope.Split(' ');
        }

        /// <summary>
        ///     Create a successful token response
        /// </summary>
        public static OAuthTokenResponse Success(string accessToken, int expiresIn, string refreshToken = null,
            string idToken = null, string scopes = null)
        {
            var response = new OAuthTokenResponse
            {
                access_token = accessToken,
                expires_in = expiresIn,
                refresh_token = refreshToken,
                id_token = idToken,
                scope = scopes,
                token_type = "Bearer"
            };
            response.MarkAsReceived();
            return response;
        }

        /// <summary>
        ///     Create an error token response
        /// </summary>
        public static OAuthTokenResponse Error(string errorCode, string errorDescription = null)
        {
            return new OAuthTokenResponse
            {
                error = errorCode,
                error_description = errorDescription
            };
        }

        public override string ToString()
        {
            if (HasError)
            {
                return $"OAuthTokenResponse[Error={error}, Description={error_description}]";
            }

            return
                $"OAuthTokenResponse[AccessToken={access_token?.Substring(0, Math.Min(20, access_token.Length))}..., ExpiresIn={expires_in}]";
        }
    }
}