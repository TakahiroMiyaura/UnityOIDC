# UnityOIDC

OAuth 2.0/OpenID Connect Authentication Package for Unity

## Overview

UnityOIDC is a comprehensive package that enables easy implementation of OAuth 2.0 authentication flows in Unity applications. It is specifically optimized for Microsoft Azure Active Directory (Entra ID) integration and provides PKCE security features with a cross-platform WebView system.

## Supported Providers

Currently, **Microsoft Entra ID (Azure AD)** is the only verified and supported provider. Support for additional providers (Google, GitHub, Okta, Auth0, etc.) is planned for future releases.

## Key Features

- **OAuth 2.0 Authorization Code Flow** - Complete authentication flow with PKCE support
- **Microsoft Entra ID Integration** - Seamless integration with Azure AD
- **Token Persistence** - Automatic token saving and session restoration
- **Secure Storage** - AES-256 encrypted token storage
- **Auto Token Refresh** - Automatic token refresh when expired
- **Comprehensive Error Handling** - Detailed error types with recovery guidance
- **Retry Mechanism** - Exponential backoff retry for network errors

## System Requirements

- Unity 6000.0.23f1 or later
- some web view package(Unity-Webview,TLabWebView...etc)

## Architecture

### Core Components

- **OAuthManager** - Main singleton managing authentication flow
- **OAuthClient** - OAuth2 protocol implementation and HTTP communication
- **OAuthConfigurationAsset** - ScriptableObject for OAuth settings (asset-based configuration)
- **OAuthConfiguration** - Authentication settings and endpoint management
- **WebViewManagerBase** - Platform-specific WebView abstraction
- **ITokenStorage** - Token persistence interface
- **SecureTokenStorage** - AES-256 encrypted storage implementation
- **OAuthError** - Structured error handling

### Package Structure

```
Assets/
├── Reseul/OpenIDConnectForUnity/          # Main package
│   ├── Runtime/
│   │   ├── Scripts/           # Core scripts
│   │   │   ├── OAuth/        # OAuth protocol implementation
│   │   │   ├── Storage/      # Token storage implementations
│   │   │   ├── Errors/       # Error types and handling
│   │   │   └── WebView/      # WebView abstraction
│   │   └── Settings/         # OAuth configuration assets (gitignore recommended)
│   ├── Editor/               # Custom editors
│   └── Prefabs/              # Pre-configured prefabs
├── Samples/OIDCForUnity/         # Sample implementation
│   ├── Scripts/              # Sample UI & WebView management
│   └── SampleScene.unity     # Demo scene
```

## Quick Start

### 1. Create OAuth Configuration Asset

1. Right-click in the Project window
2. Select **Create > UnityOIDC > OAuth Configuration**
3. Configure the asset with your Microsoft Entra ID settings:
   - Client ID
   - Tenant ID
   - Redirect URI
   - Scopes

### 2. Setup OAuthManager

1. Add **OAuthManager** component to a GameObject
2. Assign your OAuth Configuration Asset to the **Configuration Asset** field
3. Assign a WebView component (implementing WebViewManagerBase)

### 3. Basic Usage

```csharp
// Start authentication
OAuthManager.Instance.Authenticate();

// Handle authentication complete
OAuthManager.Instance.OnAuthenticationComplete += (token) => {
    Debug.Log($"Authenticated! Token expires at: {token.ExpiresOn}");
};

// Handle errors
OAuthManager.Instance.OnAuthenticationErrorDetail += (error) => {
    Debug.LogError($"Error: {error.Message}");
    Debug.Log($"Suggested action: {error.SuggestedAction}");
};
```

### Session Persistence

The package automatically saves and restores tokens:

```csharp
// Session is automatically restored on startup (if autoRestoreSession is enabled)
// You can also manually restore:
bool restored = await OAuthManager.Instance.TryRestoreSessionAsync();

// Check authentication status
if (OAuthManager.Instance.IsAuthenticated)
{
    // User is already authenticated
    string token = OAuthManager.Instance.GetAccessToken();
}
```

### Getting Access Token with Auto-Refresh

```csharp
// Automatically refreshes token if expired
string token = await OAuthManager.Instance.GetAccessTokenAsync();

if (token != null)
{
    // Use the token for API calls
    request.SetRequestHeader("Authorization", $"Bearer {token}");
}
```

## Configuration Options

### OAuthManager Settings (Inspector)

| Setting | Default | Description |
|---------|---------|-------------|
| Configuration Asset | - | Reference to OAuth Configuration Asset |
| Use Secure Storage | true | Enable AES-256 encrypted token storage |
| Auto Save Tokens | true | Automatically save tokens after authentication |
| Auto Restore Session | true | Restore session from storage on startup |
| Auto Refresh Tokens | true | Automatically refresh expired tokens |

### OAuth Configuration Asset Settings

Create via **Assets > Create > UnityOIDC > OAuth Configuration**

| Setting | Description |
|---------|-------------|
| Provider | OAuth provider (currently Microsoft Entra ID only) |
| Authority Host | Base URL of the identity provider (default: https://login.microsoftonline.com) |
| Client ID | Your Azure AD application client ID |
| Client Secret | Secret for confidential clients (leave empty for public clients) |
| Tenant ID | Azure AD tenant ID (or "common" for multi-tenant) |
| Redirect URI | Callback URL for OAuth flow |
| Scopes | Requested permission scopes (e.g., openid, profile, User.Read) |
| Use PKCE | Enable PKCE security (recommended) |

### Security: Excluding Credentials from Git

Configuration assets may contain sensitive credentials. To exclude them from version control:

1. Store your configuration assets in `Assets/Reseul/OpenIDConnectForUnity/Runtime/Settings/`
2. Rename `.gitignore.sample` to `.gitignore` in that directory, or add to your project's `.gitignore`:

```gitignore
# OAuth Configuration Assets - Contains sensitive credentials
Assets/Reseul/OpenIDConnectForUnity/Runtime/Settings/*.asset
Assets/Reseul/OpenIDConnectForUnity/Runtime/Settings/*.asset.meta
```

This allows team members to create their own configuration assets locally without accidentally committing credentials.

## Error Handling

### Error Types

The package provides detailed error information through `OAuthError`:

```csharp
OAuthManager.Instance.OnAuthenticationErrorDetail += (error) => {
    switch (error.Type)
    {
        case OAuthErrorType.Network:
            // Network connectivity issue
            break;
        case OAuthErrorType.TokenExpired:
            // Token has expired
            break;
        case OAuthErrorType.RefreshTokenExpired:
            // User needs to re-authenticate
            break;
        case OAuthErrorType.InvalidConfiguration:
            // Configuration error
            break;
    }

    // Check if error is recoverable
    if (error.IsRecoverable)
    {
        // Can retry the operation
    }

    // Check if user action is required
    if (error.RequiresUserAction)
    {
        // Show UI for user to take action
    }

    // Get suggested action for user
    ShowMessage(error.SuggestedAction);
};
```

### Retry with Exponential Backoff

```csharp
// Retry token refresh with exponential backoff
bool success = await OAuthManager.Instance.TryRefreshTokenWithRetryAsync(
    maxRetries: 3,
    initialDelayMs: 1000
);

// Retry session restoration
bool restored = await OAuthManager.Instance.TryRestoreSessionWithRetryAsync();
```

## Token Storage

### Built-in Storage Options

1. **SecureTokenStorage** (default) - AES-256 encrypted storage using device-specific keys
2. **PlayerPrefsTokenStorage** - Simple unencrypted storage for development

### Custom Storage

Implement `ITokenStorage` for custom storage backends:

```csharp
public class CustomTokenStorage : ITokenStorage
{
    public Task<bool> SaveTokenAsync(OAuthTokenResponse token) { ... }
    public Task<OAuthTokenResponse> LoadTokenAsync() { ... }
    public Task<bool> ClearTokenAsync() { ... }
    public Task<bool> HasTokenAsync() { ... }
}

// Set custom storage
OAuthManager.Instance.SetTokenStorage(new CustomTokenStorage());
```

## Usage

1. Create an **OAuth Configuration Asset** via Assets > Create > UnityOIDC > OAuth Configuration
2. Configure client credentials in the asset (Client ID, Redirect URI, Scopes, etc.)
3. Attach **OAuthManager** component to a GameObject in your scene
4. Assign the Configuration Asset to OAuthManager
5. Set up WebView management for target platform
6. Call **Authenticate()** method to start OAuth2 flow
7. Handle authentication events and token management

## Getting Started

1. Import the UnityOIDC package into your Unity project
2. Get a WebView package and import it (e.g., Unity-WebView, TLabWebView)
3. Create a WebView management component that inherits from `WebViewManagerBase` class
4. Create an OAuth Configuration Asset:
   - Right-click in Project window > **Create > UnityOIDC > OAuth Configuration**
   - Configure your Microsoft Entra ID settings (Client ID, Tenant ID, Redirect URI, etc.)
5. Set up the OAuthManager:
   - Add `OAuthManager` component to a GameObject
   - Assign your OAuth Configuration Asset
   - Assign your WebView component
6. (Optional) For team projects, add configuration assets to `.gitignore` to protect credentials
7. Run the scene and test the authentication flow

## WebViewManagerBase Specification

The `WebViewManagerBase` is an abstract class that provides a standardized interface for different WebView implementations across platforms. It serves as the foundation for integrating various WebView packages with the OAuth2 authentication flow.

### Abstract Class Structure

```csharp
public abstract class WebViewManagerBase : MonoBehaviour
{
    // Unity Events for WebView callbacks
    public UnityEvent<string> OnCallback;
    public UnityEvent<string> OnError;
    public UnityEvent<string> OnLoad;
    public UnityEvent<string> OnStarted;

    // Abstract methods that must be implemented
    public abstract void Close();
    public abstract void Open(string url);
    public abstract void Initialize();
}
```

### Required Implementation Methods

- **Initialize()** - Set up the WebView component and register event handlers
- **Open(string url)** - Display the WebView and navigate to the specified URL
- **Close()** - Hide or close the WebView

### Unity Events

- **OnLoad** - Triggered when a page finishes loading (used for OAuth callback detection)
- **OnCallback** - General callback for WebView interactions
- **OnError** - Error handling for WebView operations
- **OnStarted** - Triggered when WebView starts loading

## Implementation Examples

### TLabWebView Implementation

```csharp
public class TLabWebViewManager : WebViewManagerBase
{
    [SerializeField]
    private BrowserContainer container;

    public override void Initialize()
    {
        container.browser.eventCallback.onPageFinish.AddListener(OnPageFinish);
    }

    public override void Open(string url)
    {
        container.gameObject.SetActive(true);
        container.browser.LoadUrl(url);
    }

    public override void Close()
    {
        container.browser.LoadUrl("");
        container.gameObject.SetActive(false);
    }

    public void OnPageFinish(string str)
    {
        OnLoad?.Invoke(str); // Essential for OAuth callback detection
    }
}
```

### Unity-WebView Implementation

```csharp
public class UnityWebViewManager : WebViewManagerBase
{
    protected WebViewObject webViewObject;

    public override void Initialize()
    {
        webViewObject = new GameObject("WebViewObject").AddComponent<WebViewObject>();
        webViewObject.Init(
            cb: str => OnCallback?.Invoke(str),
            err: err => OnError?.Invoke(err),
            ld: ld => OnLoad?.Invoke(ld), // Essential for OAuth callback detection
            started: started => OnStarted?.Invoke(started),
            enableWKWebView: true);

        webViewObject.SetMargins(100, 100, 100, 100);
    }

    public override void Open(string url)
    {
        if (webViewObject != null)
        {
            webViewObject.LoadURL(url);
            webViewObject.SetVisibility(true);
        }
    }

    public override void Close()
    {
        if (webViewObject != null)
        {
            webViewObject.SetVisibility(false);
        }
    }
}
```

### Implementation Guidelines

1. **OnLoad Event**: Always ensure the `OnLoad` event is properly triggered when pages finish loading. This is crucial for OAuth callback URL detection.

2. **Lifecycle Management**: Properly handle WebView initialization, opening, and closing to prevent memory leaks.

3. **Platform Considerations**: Consider platform-specific behaviors and configurations in your implementation.

4. **Error Handling**: Implement proper error handling through the `OnError` event.

5. **UI Integration**: Ensure smooth integration with your application's UI flow.

## API Reference

See [Documentation/API.md](Documentation/API.md) for complete API reference.

## Troubleshooting

See [Documentation/Troubleshooting.md](Documentation/Troubleshooting.md) for common issues and solutions.

## License

Copyright (c) 2025 Takahiro Miyaura
Released under the Boost Software License 1.0
