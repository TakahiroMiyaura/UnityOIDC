# Troubleshooting Guide

This guide covers common issues and solutions when using UnityOIDC.

## Authentication Issues

### "Client ID has not been configured"

**Error:** `OAuthError: Client ID has not been configured (still using default value)`

**Cause:** The Client ID is still set to the default placeholder value.

**Solution:**
1. Open your OAuthAuthManager component in the Inspector
2. Enter your actual OAuth Client ID from Azure Portal / Identity Provider
3. Make sure there are no leading/trailing spaces

### "Invalid state parameter - possible CSRF attack"

**Error:** `OAuthError: Security validation failed - state parameter mismatch`

**Cause:** The state parameter returned from the authorization server doesn't match the original request.

**Solution:**
- This is a security feature. Try authenticating again.
- If the issue persists, check if your redirect URI is being modified by a proxy or firewall.
- Ensure you're not calling `Authenticate()` multiple times simultaneously.

### "No refresh token available"

**Error:** `OAuthError: No refresh token available`

**Cause:** The OAuth provider didn't return a refresh token, or the token has been cleared.

**Solution:**
1. Check your OAuth scopes - include `offline_access` for Azure AD to get refresh tokens
2. Verify that your application is configured to issue refresh tokens in the identity provider
3. Check if `SignOut()` was called, which clears all tokens

### Token Refresh Fails

**Error:** `OAuthError: invalid_grant`

**Cause:** The refresh token has expired or been revoked.

**Solution:**
```csharp
OAuthAuthManager.Instance.OnAuthenticationErrorDetail += (error) => {
    if (error.Type == OAuthErrorType.RefreshTokenExpired ||
        error.Type == OAuthErrorType.InvalidGrant)
    {
        // Clear stored tokens and re-authenticate
        await OAuthAuthManager.Instance.SignOutAsync();
        OAuthAuthManager.Instance.Authenticate();
    }
};
```

## Network Issues

### "Network connection error"

**Error:** `OAuthError: Network connectivity issue`

**Cause:** Unable to reach the OAuth server.

**Solution:**
1. Check internet connectivity
2. Verify the authority host URL is correct
3. Check if a firewall is blocking the connection
4. Use retry mechanism:

```csharp
bool success = await OAuthAuthManager.Instance.TryRefreshTokenWithRetryAsync(
    maxRetries: 3,
    initialDelayMs: 1000
);
```

### Request Timeout

**Error:** `OAuthError: The request timed out`

**Cause:** The server took too long to respond.

**Solution:**
- Check network stability
- The package will automatically retry recoverable errors
- Consider increasing timeout in HttpClient if available

## Configuration Issues

### "Redirect URI is not a valid URL"

**Error:** `OAuthError: Redirect URI is not a valid URL`

**Cause:** The redirect URI format is invalid.

**Solution:**
1. Ensure the redirect URI starts with a valid scheme (http:// or https://)
2. Check for typos in the URL
3. Example valid URIs:
   - `http://localhost:8080/callback`
   - `https://myapp.example.com/auth/callback`
   - `myapp://oauth/callback` (custom scheme)

### WebView Not Opening

**Cause:** WebView component is not properly configured.

**Solution:**
1. Ensure WebViewManagerBase implementation is attached to a GameObject
2. Check that the WebView reference is set in OAuthAuthManager
3. Verify WebView package is properly imported
4. Check platform-specific requirements for your WebView package

## Token Storage Issues

### Tokens Not Persisting After App Restart

**Cause:** Token storage might be failing silently.

**Solution:**
1. Check if `autoSaveTokens` is enabled
2. Verify storage is working:

```csharp
// Manually test storage
bool hasToken = await OAuthAuthManager.Instance.TokenStorage.HasTokenAsync();
Debug.Log($"Has stored token: {hasToken}");
```

3. On some platforms, PlayerPrefs may have size limits
4. Check for encryption errors in SecureTokenStorage

### "Failed to decrypt token"

**Cause:** The encryption key has changed (device ID changed, app reinstalled).

**Solution:**
- The package automatically clears corrupted tokens
- User will need to re-authenticate
- This is expected behavior for security

## Platform-Specific Issues

### iOS: WebView Not Displaying

**Solution:**
1. Ensure `NSAppTransportSecurity` is configured in Info.plist if using HTTP
2. Check that WKWebView is enabled in your WebView implementation
3. Verify iOS deployment target is compatible with your WebView package

### Android: Redirect Not Working

**Solution:**
1. Add intent filter for custom URI scheme in AndroidManifest.xml
2. Ensure WebView has JavaScript enabled
3. Check for SSL certificate issues on older Android versions

### Editor: Authentication Opens External Browser

**Note:** This is expected behavior. In the Unity Editor, authentication opens the default system browser instead of WebView.

**For development:**
```csharp
#if UNITY_EDITOR
    // Editor uses system browser
    Application.OpenURL(authorizationUrl);
#else
    // Runtime uses WebView
    webView.Open(authorizationUrl);
#endif
```

## Error Codes Reference

| Error Code | Type | Description | Recovery |
|------------|------|-------------|----------|
| invalid_grant | InvalidGrant | Authorization code expired | Re-authenticate |
| invalid_client | InvalidClient | Wrong client credentials | Check configuration |
| invalid_scope | InvalidScope | Requested scope not allowed | Adjust scopes |
| access_denied | AccessDenied | User denied permission | Request user consent |
| server_error | ServerError | OAuth server error | Retry later |

## Debug Logging

Enable detailed logging for debugging:

```csharp
// Subscribe to all events for debugging
OAuthAuthManager.Instance.OnAuthenticationStarted += () => {
    Debug.Log("Authentication started");
};

OAuthAuthManager.Instance.OnAuthorizationUrlReady += (url) => {
    Debug.Log($"Auth URL: {url}");
};

OAuthAuthManager.Instance.OnAuthenticationComplete += (token) => {
    Debug.Log($"Success! Expires: {token.ExpiresOn}");
};

OAuthAuthManager.Instance.OnAuthenticationErrorDetail += (error) => {
    Debug.LogError($"Error [{error.Type}]: {error.Message}");
    Debug.Log($"Recoverable: {error.IsRecoverable}");
    Debug.Log($"Suggested: {error.SuggestedAction}");
};

OAuthAuthManager.Instance.OnSessionRestored += (token) => {
    Debug.Log("Session restored from storage");
};

OAuthAuthManager.Instance.OnSessionRestoreFailed += (reason) => {
    Debug.Log($"Session restore failed: {reason}");
};
```

## Getting Help

If you encounter issues not covered in this guide:

1. Check the [GitHub Issues](https://github.com/TakahiroMiyaura/UnityOIDC/issues)
2. Enable debug logging and capture the full error output
3. Include Unity version, platform, and package version in bug reports
