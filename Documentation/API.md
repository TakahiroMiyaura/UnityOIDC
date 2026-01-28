# API Reference

Complete API documentation for UnityOIDC.

## OAuthAuthManager

Main singleton class for managing OAuth2 authentication.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Instance` | `OAuthAuthManager` | Singleton instance |
| `IsAuthenticated` | `bool` | True if user is authenticated with valid token |
| `IsAuthenticating` | `bool` | True if authentication is in progress |
| `IsRefreshing` | `bool` | True if token refresh is in progress |
| `CurrentTokenResponse` | `OAuthTokenResponse` | Current token data |
| `Configuration` | `OAuthConfiguration` | Current OAuth configuration |
| `TokenStorage` | `ITokenStorage` | Current token storage implementation |
| `LastError` | `OAuthError` | Most recent error that occurred |

### Methods

#### Authentication

```csharp
void Authenticate()
```
Start the OAuth2 authentication process. Opens WebView for user login.

```csharp
void RefreshToken()
```
Manually refresh the current access token using the refresh token.

```csharp
Task<bool> TryRefreshTokenAsync(CancellationToken cancellationToken = default)
```
Attempt to refresh token asynchronously. Returns true if successful.

```csharp
Task<bool> TryRefreshTokenWithRetryAsync(int maxRetries = 3, int initialDelayMs = 1000, CancellationToken cancellationToken = default)
```
Retry token refresh with exponential backoff.

```csharp
void CancelAuthentication()
```
Cancel the current authentication or token refresh process.

```csharp
CancellationToken GetAuthenticationCancellationToken()
```
Get a CancellationToken for the current authentication session.

```csharp
void SignOut()
```
Sign out and clear all tokens (synchronous).

```csharp
Task SignOutAsync()
```
Sign out and clear all tokens (asynchronous, clears storage).

#### Token Management

```csharp
string GetAccessToken()
```
Get current access token. Returns null if expired or not authenticated.

```csharp
Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
```
Get access token with automatic refresh if expired.

#### Session Persistence

```csharp
Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
```
Attempt to restore session from stored tokens.

```csharp
Task<bool> TryRestoreSessionWithRetryAsync(int maxRetries = 3, int initialDelayMs = 1000, CancellationToken cancellationToken = default)
```
Retry session restoration with exponential backoff.

```csharp
Task<bool> SaveTokenAsync()
```
Manually save current token to storage.

```csharp
Task<bool> ClearStoredTokenAsync()
```
Clear stored token from storage.

#### Configuration

```csharp
void UpdateConfiguration(OAuthConfiguration newConfiguration)
```
Update OAuth configuration at runtime.

```csharp
OAuthError ValidateConfiguration()
```
Validate current configuration. Returns OAuthError if invalid, null if valid.

```csharp
bool IsConfigurationValid()
```
Check if configuration is valid.

```csharp
void SetTokenStorage(ITokenStorage storage)
```
Set custom token storage implementation.

### Events

| Event | Type | Description |
|-------|------|-------------|
| `OnAuthenticationStarted` | `Action` | Fired when authentication begins |
| `OnAuthorizationUrlReady` | `Action<string>` | Fired with authorization URL |
| `OnAuthenticationComplete` | `Action<OAuthTokenResponse>` | Fired on successful authentication |
| `OnAuthenticationError` | `Action<string>` | Fired with error message |
| `OnAuthenticationErrorDetail` | `Action<OAuthError>` | Fired with detailed error info |
| `OnAuthenticationCancelled` | `Action` | Fired when authentication is cancelled |
| `OnSessionRestored` | `Action<OAuthTokenResponse>` | Fired when session is restored |
| `OnSessionRestoreFailed` | `Action<string>` | Fired when session restore fails |
| `OnTokenRefreshed` | `Action<OAuthTokenResponse>` | Fired when token is refreshed |

---

## OAuthTokenResponse

Represents the OAuth token response from the authorization server.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `access_token` | `string` | The access token |
| `refresh_token` | `string` | The refresh token |
| `id_token` | `string` | The ID token (OpenID Connect) |
| `expires_in` | `int` | Token lifetime in seconds |
| `token_type` | `string` | Token type (usually "Bearer") |
| `scope` | `string` | Granted scopes (space-separated) |
| `ReceivedAt` | `DateTime` | When the token was received |
| `ExpiresOn` | `DateTime` | Calculated expiration time |
| `HasError` | `bool` | True if response contains an error |
| `IsSuccess` | `bool` | True if response is successful |

### Methods

```csharp
string[] GetScopes()
```
Get granted scopes as an array.

```csharp
void MarkAsReceived()
```
Set ReceivedAt to current UTC time.

### Static Factory Methods

```csharp
static OAuthTokenResponse Success(string accessToken, int expiresIn,
    string refreshToken = null, string idToken = null, string scopes = null)
```
Create a successful token response.

```csharp
static OAuthTokenResponse Error(string errorCode, string errorDescription = null)
```
Create an error token response.

---

## OAuthError

Represents a detailed OAuth error.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Type` | `OAuthErrorType` | Error category |
| `Message` | `string` | Human-readable error message |
| `ErrorCode` | `string` | OAuth error code from server |
| `InnerException` | `Exception` | Underlying exception if any |
| `Timestamp` | `DateTime` | When the error occurred |
| `IsRecoverable` | `bool` | True if retry might succeed |
| `RequiresUserAction` | `bool` | True if user interaction needed |
| `SuggestedAction` | `string` | Suggested action for user |

### Static Factory Methods

```csharp
static OAuthError FromOAuthErrorCode(string errorCode, string errorDescription = null)
static OAuthError NetworkError(string message, Exception ex = null)
static OAuthError TimeoutError(string message = "The request timed out")
static OAuthError ConfigurationError(string message)
static OAuthError TokenExpiredError()
static OAuthError RefreshTokenExpiredError()
static OAuthError StateMismatchError()
static OAuthError UserCancelledError()
static OAuthError StorageError(string message, Exception ex = null)
static OAuthError NotInitializedError(string component = "OAuthAuthManager")
static OAuthError ParseError(string message, Exception ex = null)
static OAuthError UnknownError(string message, Exception ex = null)
```

---

## OAuthErrorType

Enumeration of error types.

| Value | Description |
|-------|-------------|
| `Unknown` | Unknown or unclassified error |
| `Network` | Network connectivity error |
| `Timeout` | Request timeout |
| `InvalidConfiguration` | Configuration error |
| `InvalidGrant` | Invalid authorization code |
| `TokenExpired` | Access token expired |
| `RefreshTokenExpired` | Refresh token expired |
| `InvalidClient` | Invalid client credentials |
| `InvalidScope` | Invalid scope requested |
| `AccessDenied` | User denied authorization |
| `UserCancelled` | User cancelled authentication |
| `StateMismatch` | CSRF protection triggered |
| `ServerError` | OAuth server error |
| `ParseError` | Response parsing error |
| `StorageError` | Token storage error |
| `NotInitialized` | Component not initialized |

---

## ITokenStorage

Interface for token storage implementations.

### Methods

```csharp
Task<bool> SaveTokenAsync(OAuthTokenResponse token)
```
Save token to storage. Returns true if successful.

```csharp
Task<OAuthTokenResponse> LoadTokenAsync()
```
Load token from storage. Returns null if not found.

```csharp
Task<bool> ClearTokenAsync()
```
Clear stored token. Returns true if successful.

```csharp
Task<bool> HasTokenAsync()
```
Check if token exists in storage.

---

## SecureTokenStorage

AES-256 encrypted token storage using device-specific keys.

### Constructors

```csharp
SecureTokenStorage()
```
Create with auto-generated device-specific encryption key.

```csharp
SecureTokenStorage(string encryptionKey)
```
Create with custom encryption key.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `StorageKey` | `string` | PlayerPrefs key used for storage |

---

## PlayerPrefsTokenStorage

Simple unencrypted token storage using Unity PlayerPrefs.

### Constructors

```csharp
PlayerPrefsTokenStorage()
```
Create with default storage key.

```csharp
PlayerPrefsTokenStorage(string customKey)
```
Create with custom storage key.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `StorageKey` | `string` | PlayerPrefs key used for storage |

---

## OAuthConfiguration

OAuth2 configuration settings.

### Properties

| Property | Type | Description |
|----------|------|-------------|
| `ClientId` | `string` | OAuth client ID |
| `TenantId` | `string` | Azure AD tenant ID |
| `RedirectUri` | `string` | OAuth redirect URI |
| `AuthorityHost` | `string` | OAuth provider host |
| `Scopes` | `string[]` | Requested scopes |
| `UsePKCE` | `bool` | Enable PKCE |
| `ResponseType` | `string` | OAuth response type |
| `ResponseMode` | `string` | OAuth response mode |
| `Prompt` | `string` | Login prompt behavior |
| `LoginHint` | `string` | Pre-fill login email |
| `DomainHint` | `string` | Hint for domain |

### Computed Properties

| Property | Type | Description |
|----------|------|-------------|
| `Authority` | `string` | Full authority URL |
| `AuthorizationEndpoint` | `string` | Authorization endpoint URL |
| `TokenEndpoint` | `string` | Token endpoint URL |
| `ScopesString` | `string` | Space-separated scopes |

### Methods

```csharp
bool IsValid()
```
Check if configuration has minimum required values.

```csharp
static OAuthConfiguration CreateDefault()
```
Create configuration with default values.

---

## WebViewManagerBase

Abstract base class for WebView implementations.

### Abstract Methods

```csharp
abstract void Initialize()
```
Initialize WebView component.

```csharp
abstract void Open(string url)
```
Open WebView and navigate to URL.

```csharp
abstract void Close()
```
Close or hide WebView.

### Unity Events

| Event | Type | Description |
|-------|------|-------------|
| `OnLoad` | `UnityEvent<string>` | Page finished loading |
| `OnCallback` | `UnityEvent<string>` | WebView callback |
| `OnError` | `UnityEvent<string>` | WebView error |
| `OnStarted` | `UnityEvent<string>` | Page started loading |

---

## Usage Examples

### Basic Authentication Flow

```csharp
public class AuthManager : MonoBehaviour
{
    void Start()
    {
        var auth = OAuthAuthManager.Instance;

        // Subscribe to events
        auth.OnAuthenticationComplete += OnAuthSuccess;
        auth.OnAuthenticationErrorDetail += OnAuthError;
        auth.OnSessionRestored += OnSessionRestored;
    }

    public void Login()
    {
        OAuthAuthManager.Instance.Authenticate();
    }

    private void OnAuthSuccess(OAuthTokenResponse token)
    {
        Debug.Log($"Logged in! Token expires: {token.ExpiresOn}");
        LoadUserData();
    }

    private void OnAuthError(OAuthError error)
    {
        if (error.IsRecoverable)
        {
            ShowRetryButton();
        }
        else if (error.RequiresUserAction)
        {
            ShowMessage(error.SuggestedAction);
        }
    }

    private void OnSessionRestored(OAuthTokenResponse token)
    {
        Debug.Log("Welcome back!");
        LoadUserData();
    }

    private async void LoadUserData()
    {
        string token = await OAuthAuthManager.Instance.GetAccessTokenAsync();
        // Use token for API calls
    }
}
```

### API Call with Token

```csharp
public async Task<string> CallApiAsync(string endpoint)
{
    string token = await OAuthAuthManager.Instance.GetAccessTokenAsync();

    if (token == null)
    {
        throw new Exception("Not authenticated");
    }

    using var request = UnityWebRequest.Get(endpoint);
    request.SetRequestHeader("Authorization", $"Bearer {token}");

    await request.SendWebRequest();

    if (request.result == UnityWebRequest.Result.Success)
    {
        return request.downloadHandler.text;
    }

    throw new Exception(request.error);
}
```

### Custom Token Storage

```csharp
public class CloudTokenStorage : ITokenStorage
{
    private readonly string userId;

    public CloudTokenStorage(string userId)
    {
        this.userId = userId;
    }

    public async Task<bool> SaveTokenAsync(OAuthTokenResponse token)
    {
        string json = JsonUtility.ToJson(token);
        // Save to cloud storage
        return await CloudService.SaveAsync($"tokens/{userId}", json);
    }

    public async Task<OAuthTokenResponse> LoadTokenAsync()
    {
        string json = await CloudService.LoadAsync($"tokens/{userId}");
        if (string.IsNullOrEmpty(json)) return null;
        return JsonUtility.FromJson<OAuthTokenResponse>(json);
    }

    public async Task<bool> ClearTokenAsync()
    {
        return await CloudService.DeleteAsync($"tokens/{userId}");
    }

    public async Task<bool> HasTokenAsync()
    {
        return await CloudService.ExistsAsync($"tokens/{userId}");
    }
}

// Usage
OAuthAuthManager.Instance.SetTokenStorage(new CloudTokenStorage(currentUserId));
```

### Cancellation Support

```csharp
using System.Threading;

public class LoginUI : MonoBehaviour
{
    private CancellationTokenSource cts;

    void Start()
    {
        OAuthAuthManager.Instance.OnAuthenticationCancelled += OnCancelled;
    }

    public void StartLogin()
    {
        OAuthAuthManager.Instance.Authenticate();
    }

    public void CancelLogin()
    {
        OAuthAuthManager.Instance.CancelAuthentication();
    }

    private void OnCancelled()
    {
        Debug.Log("Login was cancelled by user");
        ShowLoginButton();
    }

    // Using CancellationToken with async operations
    public async void LoadDataWithTimeout()
    {
        cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(30)); // 30 second timeout

        try
        {
            string token = await OAuthAuthManager.Instance.GetAccessTokenAsync(cts.Token);
            if (token != null)
            {
                await LoadUserData(token);
            }
        }
        catch (OperationCanceledException)
        {
            Debug.Log("Operation timed out or was cancelled");
        }
        finally
        {
            cts?.Dispose();
            cts = null;
        }
    }

    void OnDestroy()
    {
        cts?.Cancel();
        cts?.Dispose();
    }
}
```
