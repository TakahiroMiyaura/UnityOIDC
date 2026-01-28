// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using Com.Reseul.UnityOIDC;
using Com.Reseul.UnityOIDC.OAuth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Simple UI for OAuth2 authentication flow
///     Provides buttons and status display for authentication
/// </summary>
public class OAuthAuthUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField]
    private Button authenticateButton;

    [SerializeField]
    private Button refreshTokenButton;

    [SerializeField]
    private Button signOutButton;


    [SerializeField]
    private TextMeshProUGUI tokenInfoText;

    [SerializeField]
    private TextMeshProUGUI urlText;

    [SerializeField]
    private TextMeshProUGUI postText;

    [SerializeField]
    private TextMeshProUGUI statusText;

    [Header("UI Configuration")]
    [SerializeField]
    private Color successColor = Color.green;

    [SerializeField]
    private Color warningColor = Color.yellow;

    [SerializeField]
    private Color errorColor = Color.red;

    [SerializeField]
    private Color infoColor = Color.blue;

    private OAuthManager authAuthManager;

    public void OnstartedPost(string str)
    {
        postText.text = str;
    }

    private void Start()
    {
        authAuthManager = OAuthManager.Instance;
        if (authAuthManager == null)
        {
            UpdateStatus("OAuthAuthManager not found in scene", errorColor);
            return;
        }

        SetupUI();
        SubscribeToEvents();
        UpdateUI();
    }

    /// <summary>
    ///     Setup UI event handlers
    /// </summary>
    private void SetupUI()
    {
        if (authenticateButton != null)
        {
            authenticateButton.onClick.AddListener(OnAuthenticateClicked);
        }

        if (refreshTokenButton != null)
        {
            refreshTokenButton.onClick.AddListener(OnRefreshTokenClicked);
        }

        if (signOutButton != null)
        {
            signOutButton.onClick.AddListener(OnSignOutClicked);
        }
    }

    /// <summary>
    ///     Subscribe to auth manager events
    /// </summary>
    private void SubscribeToEvents()
    {
        if (authAuthManager != null)
        {
            authAuthManager.OnAuthenticationComplete += OnAuthenticationComplete;
            authAuthManager.OnAuthenticationError += OnAuthenticationError;
            authAuthManager.OnAuthenticationStarted += OnAuthenticationStarted;
            authAuthManager.OnAuthorizationUrlReady += OnAuthorizationUrlReady;
            authAuthManager.OnTokenRefreshed+= (tokenResponse) => { UpdateUI(); };
        }
    }

    /// <summary>
    ///     Update UI state based on authentication status
    /// </summary>
    private void UpdateUI()
    {
        if (authAuthManager == null)
            return;

        var isAuthenticated = authAuthManager.IsAuthenticated;
        var isAuthenticating = authAuthManager.IsAuthenticating;

        // Update button states
        SetButtonEnabled(authenticateButton, !isAuthenticated && !isAuthenticating);
        SetButtonEnabled(refreshTokenButton, isAuthenticated && !isAuthenticating);
        SetButtonEnabled(signOutButton, isAuthenticated);

        // Update status text
        if (statusText != null && string.IsNullOrEmpty(statusText.text))
        {
            if (isAuthenticated)
            {
                UpdateStatus("Authenticated", successColor);
            }
            else if (isAuthenticating)
            {
                UpdateStatus("Authenticating...", infoColor);
            }
            else
            {
                UpdateStatus("Not authenticated", infoColor);
            }
        }

        // Update token information
        UpdateTokenInfo();
    }

    /// <summary>
    ///     Update token information display
    /// </summary>
    private void UpdateTokenInfo()
    {
        if (tokenInfoText == null || authAuthManager == null)
            return;

        var tokenResponse = authAuthManager.CurrentTokenResponse;
        if (tokenResponse != null && tokenResponse.IsSuccess)
        {
            var tokenInfo =
                $"Access Token: {tokenResponse.access_token?.Substring(0, Math.Min(20, tokenResponse.access_token.Length))}...\n";
            tokenInfo += $"Token Type: {tokenResponse.token_type}\n";
            tokenInfo += $"Expires In: {tokenResponse.expires_in} seconds\n";
            tokenInfo += $"Expires On: {tokenResponse.ExpiresOn:yyyy-MM-dd HH:mm:ss} UTC\n";
            tokenInfo += $"Scopes: {string.Join(", ", tokenResponse.GetScopes())}\n";

            if (!string.IsNullOrEmpty(tokenResponse.refresh_token))
            {
                tokenInfo +=
                    $"Refresh Token: {tokenResponse.refresh_token.Substring(0, Math.Min(20, tokenResponse.refresh_token.Length))}...";
            }

            tokenInfoText.text = tokenInfo;
        }
        else
        {
            tokenInfoText.text = "No token information available";
        }
    }

    #region Unity Lifecycle

    private void OnDestroy()
    {
        // Unsubscribe from events
        if (authAuthManager != null)
        {
            authAuthManager.OnAuthenticationComplete -= OnAuthenticationComplete;
            authAuthManager.OnAuthenticationError -= OnAuthenticationError;
            authAuthManager.OnAuthenticationStarted -= OnAuthenticationStarted;
            authAuthManager.OnAuthorizationUrlReady -= OnAuthorizationUrlReady;
        }

        // Remove UI event handlers
        if (authenticateButton != null)
        {
            authenticateButton.onClick.RemoveListener(OnAuthenticateClicked);
        }

        if (refreshTokenButton != null)
        {
            refreshTokenButton.onClick.RemoveListener(OnRefreshTokenClicked);
        }

        if (signOutButton != null)
        {
            signOutButton.onClick.RemoveListener(OnSignOutClicked);
        }
    }

    #endregion

    #region Button Event Handlers

    private void OnAuthenticateClicked()
    {
        if (authAuthManager != null)
        {
            UpdateStatus("Starting authentication...", infoColor);
            SetButtonsEnabled(false);
            authAuthManager.Authenticate();
        }
    }

    private void OnRefreshTokenClicked()
    {
        if (authAuthManager != null)
        {
            UpdateStatus("Refreshing token...", infoColor);
            SetButtonsEnabled(false);
            authAuthManager.RefreshToken();
        }
    }

    private void OnSignOutClicked()
    {
        if (authAuthManager != null)
        {
            UpdateStatus("Signing out...", infoColor);
            authAuthManager.SignOut();
            UpdateStatus("Signed out", successColor);
            UpdateUI();
        }
    }

    #endregion

    #region Auth Manager Event Handlers

    private void OnAuthenticationComplete(OAuthTokenResponse tokenResponse)
    {
        UpdateStatus($"Authentication successful! Token expires in {tokenResponse.expires_in} seconds", successColor);
        SetButtonsEnabled(true);
        UpdateUI();
    }

    private void OnAuthenticationError(string error)
    {
        UpdateStatus($"Authentication failed: {error}", errorColor);
        SetButtonsEnabled(true);
        UpdateUI();
    }

    private void OnAuthenticationStarted()
    {
        UpdateStatus("Authentication started - please complete authorization in your browser", infoColor);
    }

    private void OnAuthorizationUrlReady(string url)
    {
        UpdateStatus("Authorization URL ready - opening browser...", infoColor);

        if (urlText != null)
        {
            urlText.text = $"Authorization URL:\n{url}";
        }

        UpdateStatus("Please complete authorization in your browser", warningColor);
    }

    #endregion

    #region UI Helper Methods

    private void UpdateStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }

        Debug.Log($"OAuthAuthUI: {message}");
    }

    private void SetButtonEnabled(Button button, bool enabled)
    {
        if (button != null)
        {
            button.interactable = enabled;
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        SetButtonEnabled(authenticateButton, enabled);
        SetButtonEnabled(refreshTokenButton, enabled);
        SetButtonEnabled(signOutButton, enabled);
    }

    #endregion

    #region Public Methods

    /// <summary>
    ///     Manually refresh the UI
    /// </summary>
    public void RefreshUI()
    {
        UpdateUI();
    }

    /// <summary>
    ///     Set custom status message
    /// </summary>
    /// <param name="message">Status message</param>
    /// <param name="isError">Whether this is an error</param>
    public void SetStatus(string message, bool isError = false)
    {
        UpdateStatus(message, isError ? errorColor : infoColor);
    }

    /// <summary>
    ///     Copy access token to clipboard
    /// </summary>
    public void CopyAccessTokenToClipboard()
    {
        var accessToken = authAuthManager?.GetAccessToken();
        if (!string.IsNullOrEmpty(accessToken))
        {
            GUIUtility.systemCopyBuffer = accessToken;
            UpdateStatus("Access token copied to clipboard", successColor);
        }
        else
        {
            UpdateStatus("No access token available", errorColor);
        }
    }

    /// <summary>
    ///     Copy authorization URL to clipboard
    /// </summary>
    public void CopyUrlToClipboard()
    {
        if (urlText != null && !string.IsNullOrEmpty(urlText.text))
        {
            var url = urlText.text.Replace("Authorization URL:\n", "");
            GUIUtility.systemCopyBuffer = url;
            UpdateStatus("Authorization URL copied to clipboard", successColor);
        }
        else
        {
            UpdateStatus("No authorization URL available", errorColor);
        }
    }

    #endregion
}