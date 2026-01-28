// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Com.Reseul.UnityOIDC.Errors;
using Com.Reseul.UnityOIDC.OAuth;
using Com.Reseul.UnityOIDC.Storage;
using Com.Reseul.UnityOIDC.WebView;
using UnityEngine;

namespace Com.Reseul.UnityOIDC
{
    /// <summary>
    ///     Main OAuth2 authentication manager for Unity
    ///     Orchestrates the complete OAuth2 authorization code flow
    /// </summary>
    public class OAuthManager : MonoBehaviour
    {
        [Header("OAuth2 Configuration")]
        [SerializeField]
        [Tooltip("Reference to the OAuth Configuration Asset. Create one via Assets > Create > UnityOIDC > OAuth Configuration")]
        private OAuthConfigurationAsset configurationAsset;

        [Header("Events")]
        /// <summary>
        ///     Event fired when authentication completes successfully
        /// </summary>
        public Action<OAuthTokenResponse> OnAuthenticationComplete;


        [Header("Web View Settings")]
        [SerializeField]
        private WebViewManagerBase webView;

        [SerializeField]
        private bool isCloseWebviewWhenGetAuthorizationCode = true;

        [Header("Token Storage Settings")]
        [SerializeField]
        [Tooltip("Enable secure token storage with encryption")]
        private bool useSecureStorage = true;

        [SerializeField]
        [Tooltip("Automatically save tokens to storage after authentication")]
        private bool autoSaveTokens = true;

        [SerializeField]
        [Tooltip("Automatically restore session on startup")]
        private bool autoRestoreSession = true;

        [SerializeField]
        [Tooltip("Automatically refresh tokens when they are about to expire")]
        private bool autoRefreshTokens = true;

        [Header("Token Revocation Settings")]
        [SerializeField]
        [Tooltip("Revoke tokens on the server when signing out")]
        private bool revokeTokensOnSignOut = true;

        [Header("Background Refresh Settings")]
        [SerializeField]
        [Tooltip("Enable background token refresh before expiration")]
        private bool enableBackgroundRefresh = true;

        [SerializeField]
        [Tooltip("Minutes before token expiration to trigger background refresh")]
        [Range(1, 30)]
        private int refreshBeforeExpirationMinutes = 5;

        [SerializeField]
        [Tooltip("Interval in seconds to check for token expiration")]
        [Range(10, 300)]
        private int backgroundCheckIntervalSeconds = 60;

        private bool isInitialized;
        private bool isRefreshing;
        private ITokenStorage tokenStorage;
        private CancellationTokenSource authenticationCts;
        private Coroutine backgroundRefreshCoroutine;

        private OAuthClient oauth2Client;
        private Utils.HttpClient httpClient;

        /// <summary>
        ///     Event fired when an authentication error occurs (simple string message)
        /// </summary>
        public Action<string> OnAuthenticationError;

        /// <summary>
        ///     Event fired when an authentication error occurs (detailed error information)
        /// </summary>
        public Action<OAuthError> OnAuthenticationErrorDetail;

        /// <summary>
        ///     Event fired when the authentication process starts
        /// </summary>
        public Action OnAuthenticationStarted;

        /// <summary>
        ///     Event fired when the authorization URL is ready and browser will be opened
        /// </summary>
        public Action<string> OnAuthorizationUrlReady;

        /// <summary>
        ///     Event fired when session is restored from storage
        /// </summary>
        public Action<OAuthTokenResponse> OnSessionRestored;

        /// <summary>
        ///     Event fired when token refresh completes
        /// </summary>
        public Action<OAuthTokenResponse> OnTokenRefreshed;

        /// <summary>
        ///     Event fired when session restoration fails
        /// </summary>
        public Action<string> OnSessionRestoreFailed;

        /// <summary>
        ///     Event fired when authentication is cancelled
        /// </summary>
        public Action OnAuthenticationCancelled;

        /// <summary>
        ///     Event fired when background refresh starts
        /// </summary>
        public Action OnBackgroundRefreshStarted;

        /// <summary>
        ///     Event fired when background refresh fails
        /// </summary>
        public Action<OAuthError> OnBackgroundRefreshFailed;

        /// <summary>
        ///     Event fired when token revocation completes
        /// </summary>
        public Action<bool> OnTokenRevoked;

        /// <summary>
        ///     The last error that occurred
        /// </summary>
        public OAuthError LastError { get; private set; }

        /// <summary>
        ///     Indicates if background refresh is currently active
        /// </summary>
        public bool IsBackgroundRefreshActive => backgroundRefreshCoroutine != null;

        /// <summary>
        ///     Singleton instance of the OAuthManager
        /// </summary>
        public static OAuthManager Instance { get; private set; }

        /// <summary>
        ///     Indicates whether the user is currently authenticated with a valid (non-expired) token
        /// </summary>
        public bool IsAuthenticated => CurrentTokenResponse != null && !IsTokenExpired(CurrentTokenResponse);

        /// <summary>
        ///     Indicates whether an authentication flow is currently in progress
        /// </summary>
        public bool IsAuthenticating => oauth2Client != null && oauth2Client.IsAuthenticating;

        /// <summary>
        ///     Indicates whether a token refresh operation is currently in progress
        /// </summary>
        public bool IsRefreshing => isRefreshing;

        /// <summary>
        ///     The current OAuth token response containing access token, refresh token, and metadata
        /// </summary>
        public OAuthTokenResponse CurrentTokenResponse { get; private set; }

        /// <summary>
        ///     The current OAuth configuration settings
        /// </summary>
        public OAuthConfiguration Configuration => configurationAsset != null ? configurationAsset.Configuration : null;

        /// <summary>
        ///     The OAuth configuration asset reference
        /// </summary>
        public OAuthConfigurationAsset ConfigurationAsset => configurationAsset;

        /// <summary>
        ///     Get the current token storage implementation
        /// </summary>
        public ITokenStorage TokenStorage => tokenStorage;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeComponents();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        ///     Initialize OAuth2 components
        /// </summary>
        private void InitializeComponents()
        {
            try
            {
                // Initialize OAuth2 client
                oauth2Client = gameObject.AddComponent<OAuthClient>();
                if (Configuration != null)
                {
                    oauth2Client.UpdateConfiguration(Configuration);
                }

                // Subscribe to OAuth2 client events
                oauth2Client.OnTokenReceived += OnTokenReceived;
                oauth2Client.OnError += OnError;
                oauth2Client.OnAuthorizationUrlReady += OnAuthUrlReady;

                // Initialize token storage
                InitializeTokenStorage();

                // Initialize HTTP client for token revocation and other requests
                httpClient = new Utils.HttpClient(this);

                isInitialized = true;
                Debug.Log("OAuthManager: Initialization completed successfully");

                webView.OnLoad.AddListener(OnLoad);
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthManager: Initialization failed - {ex.Message}");
                isInitialized = false;
            }
        }

        /// <summary>
        ///     Initialize token storage based on configuration
        /// </summary>
        private void InitializeTokenStorage()
        {
            if (useSecureStorage)
            {
                tokenStorage = new SecureTokenStorage();
                Debug.Log("OAuthManager: Using secure token storage");
            }
            else
            {
                tokenStorage = new PlayerPrefsTokenStorage();
                Debug.Log("OAuthManager: Using PlayerPrefs token storage");
            }
        }

        /// <summary>
        ///     Set a custom token storage implementation
        /// </summary>
        /// <param name="storage">Custom token storage implementation</param>
        public void SetTokenStorage(ITokenStorage storage)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            tokenStorage = storage;
            Debug.Log($"OAuthManager: Token storage set to {storage.GetType().Name}");
        }

        private async void Start()
        {
            if (autoRestoreSession && isInitialized)
            {
                await TryRestoreSessionAsync();
            }
        }

        /// <summary>
        ///     Callback handler for WebView URL load events to detect authorization callback
        /// </summary>
        /// <param name="str">The loaded URL string</param>
        public void OnLoad(string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return;
            }

            var uri = new Uri(str);
            if (Configuration != null && Configuration.RedirectUri.Equals(uri.GetLeftPart(UriPartial.Path)))
            {
                var queryParams = HttpUtility.ParseQueryString(uri.Query);
                var code = queryParams.Get("code");
                var state = queryParams.Get("state");
                OnAuthorizationCallback(code, state);
                if (isCloseWebviewWhenGetAuthorizationCode)
                {
                    webView.Close();
                }
            }
        }

        /// <summary>
        ///     Start the OAuth2 authentication process
        /// </summary>
        public void Authenticate()
        {
            if (!isInitialized)
            {
                RaiseError(OAuthError.NotInitializedError());
                return;
            }

            if (IsAuthenticating)
            {
                Debug.LogWarning("OAuthManager: Authentication already in progress");
                return;
            }

            // Validate configuration before starting
            var validationError = ValidateConfiguration();
            if (validationError != null)
            {
                RaiseError(validationError);
                return;
            }

            Debug.Log("OAuthManager: Starting authentication flow");

            try
            {
                // Create new cancellation token source for this authentication session
                authenticationCts?.Cancel();
                authenticationCts?.Dispose();
                authenticationCts = new CancellationTokenSource();

                // Start OAuth2 authorization
                oauth2Client.StartAuthorization();
                OnAuthenticationStarted?.Invoke();
            }
            catch (Exception ex)
            {
                RaiseError(OAuthError.UnknownError($"Failed to start authentication: {ex.Message}", ex));
            }
        }

        /// <summary>
        ///     Cancel the current authentication process
        /// </summary>
        public void CancelAuthentication()
        {
            if (!IsAuthenticating && !isRefreshing)
            {
                Debug.LogWarning("OAuthManager: No active authentication to cancel");
                return;
            }

            Debug.Log("OAuthManager: Cancelling authentication");

            // Cancel via CancellationTokenSource
            authenticationCts?.Cancel();

            // Cancel on OAuth client
            if (oauth2Client != null && oauth2Client.IsAuthenticating)
            {
                oauth2Client.CancelAuthentication();
            }

            isRefreshing = false;
            OnAuthenticationCancelled?.Invoke();
        }

        /// <summary>
        ///     Get the cancellation token for the current authentication session
        /// </summary>
        /// <returns>CancellationToken for the current session</returns>
        public CancellationToken GetAuthenticationCancellationToken()
        {
            if (authenticationCts == null || authenticationCts.IsCancellationRequested)
            {
                authenticationCts?.Dispose();
                authenticationCts = new CancellationTokenSource();
            }
            return authenticationCts.Token;
        }

        /// <summary>
        ///     Refresh the current access token
        /// </summary>
        public void RefreshToken()
        {
            if (CurrentTokenResponse == null || string.IsNullOrEmpty(CurrentTokenResponse.refresh_token))
            {
                RaiseError(new OAuthError(OAuthErrorType.RefreshTokenExpired,
                    "No refresh token available"));
                return;
            }

            if (isRefreshing)
            {
                Debug.LogWarning("OAuthManager: Token refresh already in progress");
                return;
            }

            isRefreshing = true;
            Debug.Log("OAuthManager: Refreshing access token");
            oauth2Client.RefreshToken(CurrentTokenResponse.refresh_token);
        }

        #region Session Persistence

        /// <summary>
        ///     Try to restore session from stored tokens
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if session was restored successfully</returns>
        public async Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
        {
            if (tokenStorage == null)
            {
                Debug.LogWarning("OAuthManager: Token storage not initialized");
                OnSessionRestoreFailed?.Invoke("Token storage not initialized");
                return false;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                Debug.Log("OAuthManager: Attempting to restore session from storage");

                var storedToken = await tokenStorage.LoadTokenAsync();
                if (storedToken == null)
                {
                    Debug.Log("OAuthManager: No stored token found");
                    OnSessionRestoreFailed?.Invoke("No stored token found");
                    return false;
                }

                cancellationToken.ThrowIfCancellationRequested();

                // Check if access token is still valid
                if (!IsTokenExpired(storedToken))
                {
                    CurrentTokenResponse = storedToken;
                    Debug.Log("OAuthManager: Session restored with valid access token");

                    // Start background refresh if enabled
                    if (enableBackgroundRefresh && backgroundRefreshCoroutine == null)
                    {
                        StartBackgroundRefresh();
                    }

                    // Fire both events for UI convenience
                    OnSessionRestored?.Invoke(storedToken);
                    OnAuthenticationComplete?.Invoke(storedToken);
                    return true;
                }

                // Access token expired, try to refresh
                if (!string.IsNullOrEmpty(storedToken.refresh_token))
                {
                    Debug.Log("OAuthManager: Access token expired, attempting refresh");
                    CurrentTokenResponse = storedToken; // Set temporarily for refresh
                    return await TryRefreshTokenAsync(cancellationToken);
                }

                Debug.Log("OAuthManager: Stored token expired and no refresh token available");
                await tokenStorage.ClearTokenAsync();
                OnSessionRestoreFailed?.Invoke("Token expired and no refresh token available");
                return false;
            }
            catch (OperationCanceledException)
            {
                Debug.Log("OAuthManager: Session restoration cancelled");
                OnAuthenticationCancelled?.Invoke();
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthManager: Failed to restore session - {ex.Message}");
                OnSessionRestoreFailed?.Invoke($"Failed to restore session: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        ///     Try to refresh the current token asynchronously
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if refresh was successful</returns>
        public Task<bool> TryRefreshTokenAsync(CancellationToken cancellationToken = default)
        {
            var tcs = new TaskCompletionSource<bool>();

            if (cancellationToken.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            if (CurrentTokenResponse == null || string.IsNullOrEmpty(CurrentTokenResponse.refresh_token))
            {
                tcs.SetResult(false);
                return tcs.Task;
            }

            if (isRefreshing)
            {
                Debug.LogWarning("OAuthManager: Token refresh already in progress");
                tcs.SetResult(false);
                return tcs.Task;
            }

            Action<OAuthTokenResponse> onSuccess = null;
            Action<string> onError = null;
            CancellationTokenRegistration? registration = null;

            void Cleanup()
            {
                OnTokenRefreshed -= onSuccess;
                OnAuthenticationError -= onError;
                registration?.Dispose();
            }

            onSuccess = (token) =>
            {
                Cleanup();
                tcs.TrySetResult(true);
            };

            onError = (error) =>
            {
                Cleanup();
                tcs.TrySetResult(false);
            };

            if (cancellationToken.CanBeCanceled)
            {
                registration = cancellationToken.Register(() =>
                {
                    Cleanup();
                    CancelAuthentication();
                    tcs.TrySetCanceled();
                });
            }

            OnTokenRefreshed += onSuccess;
            OnAuthenticationError += onError;

            RefreshToken();

            return tcs.Task;
        }

        /// <summary>
        ///     Save current token to storage
        /// </summary>
        /// <returns>True if save was successful</returns>
        public async Task<bool> SaveTokenAsync()
        {
            if (tokenStorage == null)
            {
                Debug.LogWarning("OAuthManager: Token storage not initialized");
                return false;
            }

            if (CurrentTokenResponse == null)
            {
                Debug.LogWarning("OAuthManager: No token to save");
                return false;
            }

            return await tokenStorage.SaveTokenAsync(CurrentTokenResponse);
        }

        /// <summary>
        ///     Clear stored token
        /// </summary>
        /// <returns>True if clear was successful</returns>
        public async Task<bool> ClearStoredTokenAsync()
        {
            if (tokenStorage == null)
            {
                return true;
            }

            return await tokenStorage.ClearTokenAsync();
        }

        /// <summary>
        ///     Revoke the current token on the OAuth server
        /// </summary>
        /// <param name="tokenToRevoke">The token to revoke (access_token or refresh_token). If null, uses current tokens.</param>
        /// <param name="tokenTypeHint">Token type hint ("access_token" or "refresh_token")</param>
        /// <returns>True if revocation was successful or if provider doesn't support revocation</returns>
        public async Task<bool> RevokeTokenAsync(string tokenToRevoke = null, string tokenTypeHint = "refresh_token")
        {
            // Check if provider supports revocation
            if (Configuration == null || !Configuration.SupportsTokenRevocation)
            {
                Debug.Log("OAuthManager: Provider does not support token revocation");
                OnTokenRevoked?.Invoke(true);
                return true;
            }

            // Determine which token to revoke
            string token = tokenToRevoke;
            if (string.IsNullOrEmpty(token))
            {
                if (CurrentTokenResponse == null)
                {
                    Debug.LogWarning("OAuthManager: No token available to revoke");
                    return false;
                }

                // Prefer refresh token, fall back to access token
                token = !string.IsNullOrEmpty(CurrentTokenResponse.refresh_token)
                    ? CurrentTokenResponse.refresh_token
                    : CurrentTokenResponse.access_token;
                tokenTypeHint = !string.IsNullOrEmpty(CurrentTokenResponse.refresh_token)
                    ? "refresh_token"
                    : "access_token";
            }

            if (string.IsNullOrEmpty(token))
            {
                Debug.LogWarning("OAuthManager: No valid token to revoke");
                return false;
            }

            Debug.Log($"OAuthManager: Revoking {tokenTypeHint}");

            try
            {
                var revocationEndpoint = Configuration.RevocationEndpoint;
                var formData = new System.Collections.Generic.Dictionary<string, string>
                {
                    ["token"] = token,
                    ["token_type_hint"] = tokenTypeHint,
                    ["client_id"] = Configuration.ClientId
                };

                var tcs = new TaskCompletionSource<bool>();

                // Use reusable HttpClient for token revocation request
                httpClient.PostFormAsync(revocationEndpoint, formData, null, response =>
                {
                    if (response.IsSuccess || response.StatusCode == 200)
                    {
                        Debug.Log("OAuthManager: Token revoked successfully");
                        tcs.TrySetResult(true);
                    }
                    else
                    {
                        // Some providers return 200 even on error, so we log but don't fail
                        Debug.LogWarning($"OAuthManager: Token revocation response: {response.StatusCode} - {response.ErrorMessage}");
                        // Revocation is best-effort, so we return true even on error
                        tcs.TrySetResult(true);
                    }
                });

                var result = await tcs.Task;
                OnTokenRevoked?.Invoke(result);
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthManager: Token revocation failed - {ex.Message}");
                OnTokenRevoked?.Invoke(false);
                return false;
            }
        }

        #endregion

        /// <summary>
        ///     Sign out and clear tokens (fire-and-forget, non-blocking)
        /// </summary>
        /// <remarks>
        ///     This method is non-blocking and returns immediately.
        ///     Use SignOutAsync for awaitable sign out with completion notification.
        /// </remarks>
        public void SignOut()
        {
            _ = SignOutAsync();
        }

        /// <summary>
        ///     Sign out and clear tokens asynchronously
        /// </summary>
        /// <param name="revokeTokens">Override the revokeTokensOnSignOut setting. If null, uses the configured value.</param>
        public async Task SignOutAsync(bool? revokeTokens = null)
        {
            Debug.Log("OAuthManager: Signing out");

            // Stop background refresh
            StopBackgroundRefresh();

            // Revoke tokens on the server if enabled
            var shouldRevoke = revokeTokens ?? revokeTokensOnSignOut;
            if (shouldRevoke && CurrentTokenResponse != null)
            {
                await RevokeTokenAsync();
            }

            CurrentTokenResponse = null;

            // Cancel any ongoing authentication
            if (IsAuthenticating || isRefreshing)
            {
                authenticationCts?.Cancel();
                authenticationCts?.Dispose();
                authenticationCts = null;

                if (oauth2Client != null && oauth2Client.IsAuthenticating)
                {
                    oauth2Client.CancelAuthentication();
                }
                isRefreshing = false;
            }

            // Clear stored tokens
            if (tokenStorage != null)
            {
                await tokenStorage.ClearTokenAsync();
            }

            Debug.Log("OAuthManager: Sign out completed (tokens cleared locally and from storage)");
        }

        /// <summary>
        ///     Get current access token (synchronous, does not auto-refresh)
        /// </summary>
        /// <returns>Access token or null if expired</returns>
        public string GetAccessToken()
        {
            if (CurrentTokenResponse == null || IsTokenExpired(CurrentTokenResponse))
            {
                return null;
            }

            return CurrentTokenResponse.access_token;
        }

        /// <summary>
        ///     Get current access token with automatic refresh if needed
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Access token or null if refresh failed</returns>
        public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        {
            if (CurrentTokenResponse == null)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Token is still valid
            if (!IsTokenExpired(CurrentTokenResponse))
            {
                return CurrentTokenResponse.access_token;
            }

            // Token expired, try to refresh if auto-refresh is enabled
            if (autoRefreshTokens && !string.IsNullOrEmpty(CurrentTokenResponse.refresh_token))
            {
                Debug.Log("OAuthManager: Token expired, attempting automatic refresh");
                var refreshSuccess = await TryRefreshTokenAsync(cancellationToken);
                if (refreshSuccess)
                {
                    return CurrentTokenResponse.access_token;
                }
            }

            return null;
        }

        /// <summary>
        ///     Check if token is expired
        /// </summary>
        /// <param name="tokenResponse">Token response to check</param>
        /// <returns>True if expired</returns>
        private bool IsTokenExpired(OAuthTokenResponse tokenResponse)
        {
            if (tokenResponse == null)
                return true;

            // Use configurable buffer for expiration check (same as background refresh threshold)
            var expirationBuffer = TimeSpan.FromMinutes(refreshBeforeExpirationMinutes);
            return DateTime.UtcNow >= tokenResponse.ExpiresOn - expirationBuffer;
        }

        #region Configuration Validation

        /// <summary>
        ///     Validate the current OAuth configuration
        /// </summary>
        /// <returns>OAuthError if validation fails, null if valid</returns>
        public OAuthError ValidateConfiguration()
        {
            if (configurationAsset == null)
            {
                return OAuthError.ConfigurationError("OAuth Configuration Asset is not assigned");
            }

            var config = Configuration;
            if (config == null)
            {
                return OAuthError.ConfigurationError("OAuth configuration is null");
            }

            // Check Client ID
            if (string.IsNullOrWhiteSpace(config.ClientId))
            {
                return OAuthError.ConfigurationError("Client ID is required");
            }

            if (config.ClientId == "your-client-id-here")
            {
                return OAuthError.ConfigurationError("Client ID has not been configured (still using default value)");
            }

            // Check Redirect URI
            if (string.IsNullOrWhiteSpace(config.RedirectUri))
            {
                return OAuthError.ConfigurationError("Redirect URI is required");
            }

            if (!Uri.TryCreate(config.RedirectUri, UriKind.Absolute, out var redirectUri))
            {
                return OAuthError.ConfigurationError($"Redirect URI is not a valid URL: {config.RedirectUri}");
            }

            // Check Authority Host
            if (string.IsNullOrWhiteSpace(config.AuthorityHost))
            {
                return OAuthError.ConfigurationError("Authority Host is required");
            }

            if (!Uri.TryCreate(config.AuthorityHost, UriKind.Absolute, out var authorityUri))
            {
                return OAuthError.ConfigurationError($"Authority Host is not a valid URL: {config.AuthorityHost}");
            }

            // Check Scopes
            if (config.Scopes == null || config.Scopes.Length == 0)
            {
                return OAuthError.ConfigurationError("At least one scope is required");
            }

            // Validate that openid scope is present for OIDC
            var hasOpenIdScope = false;
            foreach (var scope in config.Scopes)
            {
                if (scope.Equals("openid", StringComparison.OrdinalIgnoreCase))
                {
                    hasOpenIdScope = true;
                    break;
                }
            }

            if (!hasOpenIdScope)
            {
                Debug.LogWarning("OAuthManager: 'openid' scope is recommended for OpenID Connect");
            }

            return null; // Configuration is valid
        }

        /// <summary>
        ///     Check if the configuration is valid
        /// </summary>
        /// <returns>True if configuration is valid</returns>
        public bool IsConfigurationValid()
        {
            return ValidateConfiguration() == null;
        }

        #endregion

        #region Retry Logic

        /// <summary>
        ///     Attempt to refresh token with retry logic
        /// </summary>
        /// <param name="maxRetries">Maximum number of retry attempts</param>
        /// <param name="initialDelayMs">Initial delay between retries in milliseconds</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if refresh was successful</returns>
        public async Task<bool> TryRefreshTokenWithRetryAsync(int maxRetries = 3, int initialDelayMs = 1000,
            CancellationToken cancellationToken = default)
        {
            for (var attempt = 0; attempt <= maxRetries; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var success = await TryRefreshTokenAsync(cancellationToken);
                if (success)
                {
                    return true;
                }

                // Check if the error is recoverable
                if (LastError != null && !LastError.IsRecoverable)
                {
                    Debug.Log($"OAuthManager: Error is not recoverable, stopping retry. Error: {LastError.Type}");
                    return false;
                }

                if (attempt < maxRetries)
                {
                    var delay = initialDelayMs * (int)Math.Pow(2, attempt); // Exponential backoff
                    Debug.Log($"OAuthManager: Retry attempt {attempt + 1}/{maxRetries} after {delay}ms");
                    await Task.Delay(delay, cancellationToken);
                }
            }

            return false;
        }

        /// <summary>
        ///     Attempt to restore session with retry logic
        /// </summary>
        /// <param name="maxRetries">Maximum number of retry attempts</param>
        /// <param name="initialDelayMs">Initial delay between retries in milliseconds</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if session was restored successfully</returns>
        public async Task<bool> TryRestoreSessionWithRetryAsync(int maxRetries = 3, int initialDelayMs = 1000,
            CancellationToken cancellationToken = default)
        {
            for (var attempt = 0; attempt <= maxRetries; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var success = await TryRestoreSessionAsync(cancellationToken);
                if (success)
                {
                    return true;
                }

                // Check if the error is recoverable (network issues, etc.)
                if (LastError != null && !LastError.IsRecoverable)
                {
                    Debug.Log($"OAuthManager: Error is not recoverable, stopping retry. Error: {LastError.Type}");
                    return false;
                }

                if (attempt < maxRetries)
                {
                    var delay = initialDelayMs * (int)Math.Pow(2, attempt); // Exponential backoff
                    Debug.Log($"OAuthManager: Retry attempt {attempt + 1}/{maxRetries} after {delay}ms");
                    await Task.Delay(delay, cancellationToken);
                }
            }

            return false;
        }

        #endregion

        #region Background Refresh

        /// <summary>
        ///     Start background token refresh monitoring
        /// </summary>
        public void StartBackgroundRefresh()
        {
            if (!enableBackgroundRefresh)
            {
                Debug.Log("OAuthManager: Background refresh is disabled");
                return;
            }

            if (backgroundRefreshCoroutine != null)
            {
                Debug.LogWarning("OAuthManager: Background refresh is already running");
                return;
            }

            backgroundRefreshCoroutine = StartCoroutine(BackgroundRefreshCoroutine());
            Debug.Log($"OAuthManager: Background refresh started (check interval: {backgroundCheckIntervalSeconds}s, refresh before: {refreshBeforeExpirationMinutes}min)");
        }

        /// <summary>
        ///     Stop background token refresh monitoring
        /// </summary>
        public void StopBackgroundRefresh()
        {
            if (backgroundRefreshCoroutine != null)
            {
                StopCoroutine(backgroundRefreshCoroutine);
                backgroundRefreshCoroutine = null;
                Debug.Log("OAuthManager: Background refresh stopped");
            }
        }

        /// <summary>
        ///     Configure background refresh settings
        /// </summary>
        /// <param name="enabled">Enable or disable background refresh</param>
        /// <param name="refreshBeforeMinutes">Minutes before expiration to trigger refresh</param>
        /// <param name="checkIntervalSeconds">Interval in seconds to check for expiration</param>
        public void ConfigureBackgroundRefresh(bool enabled, int refreshBeforeMinutes = 5, int checkIntervalSeconds = 60)
        {
            enableBackgroundRefresh = enabled;
            refreshBeforeExpirationMinutes = Mathf.Clamp(refreshBeforeMinutes, 1, 30);
            backgroundCheckIntervalSeconds = Mathf.Clamp(checkIntervalSeconds, 10, 300);

            if (!enabled && backgroundRefreshCoroutine != null)
            {
                StopBackgroundRefresh();
            }

            Debug.Log($"OAuthManager: Background refresh configured - enabled: {enabled}, refresh before: {refreshBeforeMinutes}min, check interval: {checkIntervalSeconds}s");
        }

        private IEnumerator BackgroundRefreshCoroutine()
        {
            var waitInterval = new WaitForSeconds(backgroundCheckIntervalSeconds);

            while (true)
            {
                yield return waitInterval;

                // Skip if not authenticated or already refreshing
                if (CurrentTokenResponse == null || isRefreshing)
                {
                    continue;
                }

                // Check if token needs refresh
                if (ShouldRefreshToken())
                {
                    Debug.Log("OAuthManager: Background refresh triggered - token expiring soon");
                    OnBackgroundRefreshStarted?.Invoke();

                    // Perform refresh
                    _ = PerformBackgroundRefreshAsync();
                }
            }
        }

        /// <summary>
        ///     Check if the token should be refreshed
        /// </summary>
        private bool ShouldRefreshToken()
        {
            if (CurrentTokenResponse == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(CurrentTokenResponse.refresh_token))
            {
                return false;
            }

            var refreshThreshold = TimeSpan.FromMinutes(refreshBeforeExpirationMinutes);
            var timeUntilExpiration = CurrentTokenResponse.ExpiresOn - DateTime.UtcNow;

            return timeUntilExpiration <= refreshThreshold && timeUntilExpiration > TimeSpan.Zero;
        }

        private async Task PerformBackgroundRefreshAsync()
        {
            try
            {
                var success = await TryRefreshTokenAsync();
                if (success)
                {
                    Debug.Log("OAuthManager: Background refresh completed successfully");
                }
                else
                {
                    Debug.LogWarning("OAuthManager: Background refresh failed");
                    OnBackgroundRefreshFailed?.Invoke(LastError ?? OAuthError.UnknownError("Background refresh failed"));
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"OAuthManager: Background refresh error - {ex.Message}");
                OnBackgroundRefreshFailed?.Invoke(OAuthError.UnknownError($"Background refresh error: {ex.Message}", ex));
            }
        }

        /// <summary>
        ///     Get the time until the token expires
        /// </summary>
        /// <returns>TimeSpan until expiration, or TimeSpan.Zero if not authenticated</returns>
        public TimeSpan GetTimeUntilExpiration()
        {
            if (CurrentTokenResponse == null)
            {
                return TimeSpan.Zero;
            }

            var timeUntilExpiration = CurrentTokenResponse.ExpiresOn - DateTime.UtcNow;
            return timeUntilExpiration > TimeSpan.Zero ? timeUntilExpiration : TimeSpan.Zero;
        }

        #endregion

        /// <summary>
        ///     Update OAuth2 configuration asset
        /// </summary>
        /// <param name="newConfigurationAsset">New configuration asset</param>
        public void UpdateConfigurationAsset(OAuthConfigurationAsset newConfigurationAsset)
        {
            if (IsAuthenticating)
            {
                Debug.LogWarning("OAuthManager: Cannot update configuration during authentication");
                return;
            }

            configurationAsset = newConfigurationAsset;

            if (oauth2Client != null && Configuration != null)
            {
                oauth2Client.UpdateConfiguration(Configuration);
            }

            Debug.Log($"OAuthManager: Configuration asset updated - {newConfigurationAsset?.name}");
        }

        /// <summary>
        ///     Update OAuth2 configuration at runtime
        ///     This updates the OAuth client directly without changing the configuration asset
        /// </summary>
        /// <param name="newConfiguration">New configuration</param>
        public void UpdateConfiguration(OAuthConfiguration newConfiguration)
        {
            if (IsAuthenticating)
            {
                Debug.LogWarning("OAuthManager: Cannot update configuration during authentication");
                return;
            }

            if (oauth2Client != null)
            {
                oauth2Client.UpdateConfiguration(newConfiguration);
            }

            Debug.Log($"OAuthManager: Configuration updated - {newConfiguration}");
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            // Stop background refresh
            StopBackgroundRefresh();

            // Clean up CancellationTokenSource
            authenticationCts?.Cancel();
            authenticationCts?.Dispose();
            authenticationCts = null;

            // Clean up event subscriptions
            if (oauth2Client != null)
            {
                oauth2Client.OnTokenReceived -= OnTokenReceived;
                oauth2Client.OnError -= OnError;
                oauth2Client.OnAuthorizationUrlReady -= OnAuthUrlReady;
            }

            // Clean up WebView event subscription
            if (webView != null)
            {
                webView.OnLoad.RemoveListener(OnLoad);
            }
        }

        #region Event Handlers

        private async void OnTokenReceived(OAuthTokenResponse tokenResponse)
        {
            var wasRefreshing = isRefreshing;
            isRefreshing = false;

            CurrentTokenResponse = tokenResponse;
            Debug.Log($"OAuthManager: Token received - Access token expires in {tokenResponse.expires_in} seconds");

            // Auto-save token to storage
            if (autoSaveTokens && tokenStorage != null)
            {
                var saved = await tokenStorage.SaveTokenAsync(tokenResponse);
                if (saved)
                {
                    Debug.Log("OAuthManager: Token automatically saved to storage");
                }
            }

            // Start background refresh if enabled and not already running
            if (enableBackgroundRefresh && backgroundRefreshCoroutine == null)
            {
                StartBackgroundRefresh();
            }

            // Fire appropriate events
            if (wasRefreshing)
            {
                OnTokenRefreshed?.Invoke(tokenResponse);
            }

            OnAuthenticationComplete?.Invoke(tokenResponse);
        }

        private void OnError(string error)
        {
            isRefreshing = false;
            Debug.LogError($"OAuthManager: Authentication error - {error}");

            // Parse and create detailed error
            var oauthError = ParseError(error);
            LastError = oauthError;

            OnAuthenticationError?.Invoke(error);
            OnAuthenticationErrorDetail?.Invoke(oauthError);
        }

        /// <summary>
        ///     Raise an error event with detailed information
        /// </summary>
        private void RaiseError(OAuthError error)
        {
            LastError = error;
            Debug.LogError($"OAuthManager: {error}");

            OnAuthenticationError?.Invoke(error.Message);
            OnAuthenticationErrorDetail?.Invoke(error);
        }

        /// <summary>
        ///     Parse an error string into an OAuthError
        /// </summary>
        private OAuthError ParseError(string errorMessage)
        {
            if (string.IsNullOrEmpty(errorMessage))
            {
                return OAuthError.UnknownError("An unknown error occurred");
            }

            var lowerMessage = errorMessage.ToLowerInvariant();

            // Check for network errors
            if (lowerMessage.Contains("network") || lowerMessage.Contains("connection") ||
                lowerMessage.Contains("unreachable") || lowerMessage.Contains("dns"))
            {
                return OAuthError.NetworkError(errorMessage);
            }

            // Check for timeout
            if (lowerMessage.Contains("timeout") || lowerMessage.Contains("timed out"))
            {
                return OAuthError.TimeoutError(errorMessage);
            }

            // Check for state mismatch
            if (lowerMessage.Contains("state") && lowerMessage.Contains("mismatch") ||
                lowerMessage.Contains("csrf"))
            {
                return OAuthError.StateMismatchError();
            }

            // Check for cancelled
            if (lowerMessage.Contains("cancel"))
            {
                return OAuthError.UserCancelledError();
            }

            // Check for OAuth error codes in the message
            if (lowerMessage.Contains("invalid_grant"))
            {
                return OAuthError.FromOAuthErrorCode("invalid_grant", errorMessage);
            }

            if (lowerMessage.Contains("invalid_client"))
            {
                return OAuthError.FromOAuthErrorCode("invalid_client", errorMessage);
            }

            if (lowerMessage.Contains("access_denied"))
            {
                return OAuthError.FromOAuthErrorCode("access_denied", errorMessage);
            }

            if (lowerMessage.Contains("invalid_scope"))
            {
                return OAuthError.FromOAuthErrorCode("invalid_scope", errorMessage);
            }

            if (lowerMessage.Contains("expired"))
            {
                if (lowerMessage.Contains("refresh"))
                {
                    return OAuthError.RefreshTokenExpiredError();
                }

                return OAuthError.TokenExpiredError();
            }

            // Check for configuration errors
            if (lowerMessage.Contains("configuration") || lowerMessage.Contains("not initialized"))
            {
                return OAuthError.ConfigurationError(errorMessage);
            }

            return OAuthError.UnknownError(errorMessage);
        }

        private void OnAuthUrlReady(string authorizationUrl)
        {
            Debug.Log("OAuthManager: Authorization URL ready");
            OnAuthorizationUrlReady?.Invoke(authorizationUrl);

            // Automatically open browser (you may want to make this configurable)
            try
            {
#if UNITY_EDITOR
                Application.OpenURL(authorizationUrl);
#else
            webView.Open(authorizationUrl);
#endif
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"OAuthManager: Failed to open browser - {ex.Message}");
            }
        }

        private void OnAuthorizationCallback(string code, string state)
        {
            Debug.Log("OAuthManager: Authorization callback received");
            oauth2Client.HandleAuthorizationCallback(code, state);
        }

        private void OnAuthorizationError(string error, string errorDescription)
        {
            Debug.LogError($"OAuthManager: Authorization error - {error}: {errorDescription}");
            oauth2Client.HandleAuthorizationError(error, errorDescription);
        }

        #endregion
    }
}