// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Collections.Generic;
using Com.Reseul.UnityOIDC.Utils;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.OAuth
{
    /// <summary>
    ///     OAuth2 client implementation for Microsoft Entra ID
    ///     Handles the complete authorization code flow with PKCE
    /// </summary>
    public class OAuthClient : MonoBehaviour
    {
        [Header("OAuth2 Configuration")]
        [SerializeField]
        private OAuthConfiguration configuration = OAuthConfiguration.CreateDefault();

        [Header("Events")]
        /// <summary>
        ///     Event fired when tokens are successfully received from the authorization server
        /// </summary>
        public Action<OAuthTokenResponse> OnTokenReceived;

        private PKCEHelper.PKCEData currentPKCE;
        private string currentState;

        private HttpClient httpClient;

        /// <summary>
        ///     Event fired when the authorization URL is ready to be opened in a browser
        /// </summary>
        public Action<string> OnAuthorizationUrlReady;

        /// <summary>
        ///     Event fired when an error occurs during the OAuth flow
        /// </summary>
        public Action<string> OnError;

        /// <summary>
        ///     Indicates whether an authorization flow is currently in progress
        /// </summary>
        public bool IsAuthenticating { get; private set; }

        /// <summary>
        ///     Gets the current OAuth configuration
        /// </summary>
        public OAuthConfiguration Configuration => configuration;

        private void Awake()
        {
            EnsureHttpClientInitialized();
        }

        /// <summary>
        ///     Ensure HttpClient is initialized
        /// </summary>
        private void EnsureHttpClientInitialized()
        {
            if (httpClient == null)
            {
                httpClient = new HttpClient(this);
            }
        }

        /// <summary>
        ///     Start the OAuth2 authorization flow
        /// </summary>
        public void StartAuthorization()
        {
            if (IsAuthenticating)
            {
                Debug.LogWarning("OAuthClient: Authorization already in progress");
                return;
            }

            if (!configuration.IsValid())
            {
                var error = "Invalid OAuth2 configuration";
                Debug.LogError($"OAuthClient: {error}");
                OnError?.Invoke(error);
                return;
            }

            Debug.Log("OAuthClient: Starting OAuth2 authorization flow");
            IsAuthenticating = true;

            try
            {
                // Generate PKCE parameters if enabled
                if (configuration.UsePKCE)
                {
                    currentPKCE = PKCEHelper.GeneratePKCE();
                }

                // Generate state parameter for CSRF protection
                currentState = PKCEHelper.GenerateState();

                // Build authorization request
                var authRequest = OAuthAuthorizationRequest.Create(
                    configuration,
                    currentState,
                    currentPKCE?.CodeChallenge);

                // Build authorization URL
                var authorizationUrl = authRequest.BuildAuthorizationUrl(configuration.AuthorizationEndpoint);

                Debug.Log($"OAuthClient: Authorization URL ready (endpoint: {configuration.AuthorizationEndpoint})");
                OnAuthorizationUrlReady?.Invoke(authorizationUrl);
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthClient: Failed to start authorization - {ex.Message}");
                IsAuthenticating = false;
                OnError?.Invoke($"Failed to start authorization: {ex.Message}");
            }
        }

        /// <summary>
        ///     Handle the authorization callback with the authorization code
        /// </summary>
        /// <param name="authorizationCode">Authorization code from callback</param>
        /// <param name="state">State parameter from callback</param>
        public void HandleAuthorizationCallback(string authorizationCode, string state)
        {
            if (!IsAuthenticating)
            {
                Debug.LogWarning("OAuthClient: No active authorization to handle callback for");
                return;
            }

            Debug.Log("OAuthClient: Handling authorization callback");

            try
            {
                // Validate state parameter
                if (state != currentState)
                {
                    throw new InvalidOperationException("Invalid state parameter - possible CSRF attack");
                }

                if (string.IsNullOrEmpty(authorizationCode))
                {
                    throw new ArgumentException("Authorization code is required");
                }

                // Exchange authorization code for tokens
                ExchangeCodeForTokens(authorizationCode);
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthClient: Failed to handle authorization callback - {ex.Message}");
                ResetAuthenticationState();
                OnError?.Invoke($"Authorization callback failed: {ex.Message}");
            }
        }

        /// <summary>
        ///     Handle authorization error from callback
        /// </summary>
        /// <param name="error">Error code</param>
        /// <param name="errorDescription">Error description</param>
        public void HandleAuthorizationError(string error, string errorDescription = null)
        {
            Debug.LogError($"OAuthClient: Authorization error - {error}: {errorDescription}");
            ResetAuthenticationState();
            OnError?.Invoke($"Authorization error: {error} - {errorDescription}");
        }

        /// <summary>
        ///     Exchange authorization code for access tokens
        /// </summary>
        /// <param name="authorizationCode">Authorization code</param>
        private void ExchangeCodeForTokens(string authorizationCode)
        {
            Debug.Log("OAuthClient: Exchanging authorization code for tokens");

            // Ensure HttpClient is initialized
            EnsureHttpClientInitialized();

            // Build token request parameters
            var tokenRequest = new Dictionary<string, string>
            {
                ["client_id"] = configuration.ClientId,
                ["grant_type"] = "authorization_code",
                ["code"] = authorizationCode,
                ["redirect_uri"] = configuration.RedirectUri,
                ["scope"] = configuration.ScopesString
            };

            // Add PKCE verifier if used
            if (configuration.UsePKCE && currentPKCE != null)
            {
                tokenRequest["code_verifier"] = currentPKCE.CodeVerifier;
            }

            // Add client_secret for confidential clients
            if (configuration.IsConfidentialClient)
            {
                tokenRequest["client_secret"] = configuration.ClientSecret;
            }

            // Make token request
            httpClient.PostFormAsync(
                configuration.TokenEndpoint,
                tokenRequest,
                null,
                OnTokenResponse);
        }

        /// <summary>
        ///     Handle token response from the server
        /// </summary>
        /// <param name="httpResponse">HTTP response</param>
        private void OnTokenResponse(HttpClient.HttpResponse httpResponse)
        {
            try
            {
                if (!httpResponse.IsSuccess)
                {
                    Debug.LogError($"OAuthClient: Token request failed (HTTP {httpResponse.StatusCode})");
                    throw new Exception($"Token request failed (HTTP {httpResponse.StatusCode}): {httpResponse.ErrorMessage}");
                }

                // Parse JSON response
                var tokenResponse = JsonUtility.FromJson<OAuthTokenResponse>(httpResponse.ResponseText);

                if (tokenResponse == null)
                {
                    throw new Exception("Failed to parse token response");
                }

                if (tokenResponse.HasError)
                {
                    throw new Exception($"Token error: {tokenResponse.error} - {tokenResponse.error_description}");
                }

                if (!tokenResponse.IsSuccess)
                {
                    throw new Exception("Token response indicates failure but no error details provided");
                }

                // Mark when the token was received for accurate expiration tracking
                tokenResponse.MarkAsReceived();

                Debug.Log($"OAuthClient: Token exchange successful (expires in {tokenResponse.expires_in}s)");

                // Reset authentication state
                ResetAuthenticationState();

                // Notify success
                OnTokenReceived?.Invoke(tokenResponse);
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthClient: Token exchange failed - {ex.Message}");

                ResetAuthenticationState();
                OnError?.Invoke($"Token exchange failed: {ex.Message}");
            }
        }

        /// <summary>
        ///     Refresh access token using refresh token
        /// </summary>
        /// <param name="refreshToken">Refresh token</param>
        public void RefreshToken(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                OnError?.Invoke("Refresh token is required");
                return;
            }

            Debug.Log("OAuthClient: Refreshing access token");

            // Ensure HttpClient is initialized
            EnsureHttpClientInitialized();

            var refreshRequest = new Dictionary<string, string>
            {
                ["client_id"] = configuration.ClientId,
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
                ["scope"] = configuration.ScopesString
            };

            // Add client_secret for confidential clients
            if (configuration.IsConfidentialClient)
            {
                refreshRequest["client_secret"] = configuration.ClientSecret;
            }

            httpClient.PostFormAsync(
                configuration.TokenEndpoint,
                refreshRequest,
                null,
                OnTokenResponse);
        }

        /// <summary>
        ///     Reset authentication state
        /// </summary>
        private void ResetAuthenticationState()
        {
            IsAuthenticating = false;
            currentPKCE = null;
            currentState = null;
        }

        /// <summary>
        ///     Cancel current authentication flow
        /// </summary>
        public void CancelAuthentication()
        {
            if (IsAuthenticating)
            {
                Debug.Log("OAuthClient: Cancelling authentication flow");
                ResetAuthenticationState();
                OnError?.Invoke("Authentication cancelled by user");
            }
        }

        /// <summary>
        ///     Update configuration at runtime
        /// </summary>
        /// <param name="newConfiguration">New configuration</param>
        public void UpdateConfiguration(OAuthConfiguration newConfiguration)
        {
            if (IsAuthenticating)
            {
                Debug.LogWarning("OAuthClient: Cannot update configuration during authentication");
                return;
            }

            configuration = newConfiguration;
            Debug.Log($"OAuthClient: Configuration updated - {newConfiguration}");
        }

        /// <summary>
        ///     Get current configuration
        /// </summary>
        /// <returns>Current OAuth2 configuration</returns>
        public OAuthConfiguration GetConfiguration()
        {
            return configuration;
        }

        private void OnDestroy()
        {
            if (IsAuthenticating)
            {
                ResetAuthenticationState();
            }
        }
    }
}
