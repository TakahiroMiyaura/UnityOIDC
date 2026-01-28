# UnityOIDC

OAuth 2.0/OpenID Connect Authentication Package for Unity

## Overview

UnityOIDC is a comprehensive package that enables easy implementation of OAuth 2.0 authentication flows in Unity applications. It is specifically optimized for Microsoft Azure Active Directory (Entra ID) integration and provides PKCE security features with a cross-platform WebView system.

## System Requirements

- Unity 6000.0.23f1 or later
- some web view package(Unity-Webview,TLabWebView...etc)

## Usage

1. Configure client credentials in **OAuthConfiguration**
2. Attach **OAuthAuthManager** to scene
3. Set up WebView management for target platform
4. Call **Authenticate()** method to start OAuth2 flow
5. Handle authentication events and token management

## Getting Started

1. Import the UnityOIDC package into your Unity project
2. Get the some Web View package and import it.
3. Create a WebView management component that inherits from WebViewManagerBase class using the WebView package imported in Step 2.
4. Open the sample scene: `Assets/Samples/UnityOIDC/SampleScene.unity`
5. Configure your OAuth2 settings in the OAuthAuthManager component
6. Set your client ID, tenant ID, and redirect URI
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
            str => OnCallback?.Invoke(str),
            err => OnError?.Invoke(err),
            httpErr => OnHttpError?.Invoke(httpErr),
            ld => OnLoad?.Invoke(ld), // Essential for OAuth callback detection
            started => OnStarted?.Invoke(started),
            hooked => OnHooked?.Invoke(hooked),
            cookie => OnCookie?.Invoke(cookie),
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

## License

Copyright (c) 2025 Takahiro Miyaura  
Released under the Boost Software License 1.0