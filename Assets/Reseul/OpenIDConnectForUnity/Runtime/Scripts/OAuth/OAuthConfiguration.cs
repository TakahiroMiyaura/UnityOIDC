// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using System;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.OAuth
{
    /// <summary>
    ///     OAuth2 configuration settings for various identity providers
    /// </summary>
    [Serializable]
    public class OAuthConfiguration
    {
        [SerializeField]
        private string authorityHost = "https://login.microsoftonline.com";

        [SerializeField]
        private string clientId;

        [SerializeField]
        [Tooltip("Client secret for confidential clients. Leave empty for public clients using PKCE.")]
        private string clientSecret = "";

        [SerializeField]
        [Tooltip("plain only.on select S256,BASE64URL-ENCODE(SHA256(ASCII(code_verifier)))")]
        private string codeChallenge;

        [SerializeField]
        [Tooltip("plain or S256")]
        private string codeChallengeMethod;

        [SerializeField]
        private string domainHint = "";

        [SerializeField]
        private string loginHint = "";

        [SerializeField]
        private string nonce = "";

        [SerializeField]
        [Tooltip("login  or none  or consent or select_account  ")]
        private string prompt = "consent";

        [SerializeField]
        private string redirectUri = "http://localhost:8080/callback";

        [SerializeField]
        [Tooltip("query or fragment or form_post")]
        private string response_mode = "query";

        [SerializeField]
        [Tooltip("code or id_token or token")]
        private string responseType = "code";

        [SerializeField]
        [Tooltip("Standard OIDC scopes. Add provider-specific scopes as needed (e.g., User.Read for Microsoft).")]
        private string[] scopes = { "openid", "profile" };

        [SerializeField]
        private string state = "";

        [SerializeField]
        private string tenantId = "common";

        [SerializeField]
        private bool usePKCE = true;

        [Header("Custom Endpoints (optional)")]
        [SerializeField]
        [Tooltip("Custom authorization endpoint URL. Leave empty to use default.")]
        private string customAuthorizationEndpoint = "";

        [SerializeField]
        [Tooltip("Custom token endpoint URL. Leave empty to use default.")]
        private string customTokenEndpoint = "";

        [SerializeField]
        [Tooltip("Custom revocation endpoint URL. Leave empty to use default.")]
        private string customRevocationEndpoint = "";

        [SerializeField]
        [Tooltip("Identity provider type for preset configurations")]
        private OAuthProvider provider = OAuthProvider.MicrosoftEntraId;

        /// <summary>
        ///     The OAuth2 client identifier registered with the identity provider
        /// </summary>
        public string ClientId
        {
            get => clientId;
            set => clientId = value;
        }

        /// <summary>
        ///     The client secret for confidential clients. Leave empty for public clients using PKCE.
        /// </summary>
        public string ClientSecret
        {
            get => clientSecret;
            set => clientSecret = value;
        }

        /// <summary>
        ///     Check if this is a confidential client (has client secret)
        /// </summary>
        public bool IsConfidentialClient => !string.IsNullOrEmpty(clientSecret);

        /// <summary>
        ///     The tenant identifier for multi-tenant identity providers (e.g., Azure AD)
        /// </summary>
        public string TenantId
        {
            get => tenantId;
            set => tenantId = value;
        }

        /// <summary>
        ///     The OAuth2 response type (e.g., "code", "id_token", "token")
        /// </summary>
        public string ResponseType
        {
            get => responseType;
            set => responseType = value;
        }

        /// <summary>
        ///     The OAuth2 response mode (e.g., "query", "fragment", "form_post")
        /// </summary>
        public string ResponseMode
        {
            get => response_mode;
            set => response_mode = value;
        }

        /// <summary>
        ///     A unique value to associate the request with the response for replay protection
        /// </summary>
        public string Nonce
        {
            get => nonce;
            set => nonce = value;
        }

        /// <summary>
        ///     A value used to maintain state between the request and callback for CSRF protection
        /// </summary>
        public string State
        {
            get => state;
            set => state = value;
        }

        /// <summary>
        ///     The prompt parameter to control authentication behavior (e.g., "login", "consent", "select_account")
        /// </summary>
        public string Prompt
        {
            get => prompt;
            set => prompt = value;
        }

        /// <summary>
        ///     A hint to pre-populate the username field in the login form
        /// </summary>
        public string LoginHint
        {
            get => loginHint;
            set => loginHint = value;
        }

        /// <summary>
        ///     A hint to accelerate user selection to a specific domain or tenant
        /// </summary>
        public string DomainHint
        {
            get => domainHint;
            set => domainHint = value;
        }

        /// <summary>
        ///     The URI where the authorization server will redirect after authentication
        /// </summary>
        public string RedirectUri
        {
            get => redirectUri;
            set => redirectUri = value;
        }

        /// <summary>
        ///     The requested OAuth2 scopes (permissions) for the access token
        /// </summary>
        public string[] Scopes
        {
            get => scopes;
            set => scopes = value;
        }

        /// <summary>
        ///     Indicates whether to use PKCE (Proof Key for Code Exchange) for enhanced security
        /// </summary>
        public bool UsePKCE
        {
            get => usePKCE;
            set => usePKCE = value;
        }

        /// <summary>
        ///     The PKCE code challenge derived from the code verifier
        /// </summary>
        public string CodeChallenge
        {
            get => codeChallenge;
            set => codeChallenge = value;
        }

        /// <summary>
        ///     The PKCE code challenge method (e.g., "plain" or "S256")
        /// </summary>
        public string CodeChallengeMethod
        {
            get => codeChallengeMethod;
            set => codeChallengeMethod = value;
        }

        /// <summary>
        ///     The base URL of the identity provider's authority (e.g., "https://login.microsoftonline.com")
        /// </summary>
        public string AuthorityHost
        {
            get => authorityHost;
            set => authorityHost = value;
        }

        /// <summary>
        ///     Custom authorization endpoint URL. Leave empty to use provider default.
        /// </summary>
        public string CustomAuthorizationEndpoint
        {
            get => customAuthorizationEndpoint;
            set => customAuthorizationEndpoint = value;
        }

        /// <summary>
        ///     Custom token endpoint URL. Leave empty to use provider default.
        /// </summary>
        public string CustomTokenEndpoint
        {
            get => customTokenEndpoint;
            set => customTokenEndpoint = value;
        }

        /// <summary>
        ///     Custom token revocation endpoint URL. Leave empty to use provider default.
        /// </summary>
        public string CustomRevocationEndpoint
        {
            get => customRevocationEndpoint;
            set => customRevocationEndpoint = value;
        }

        /// <summary>
        ///     The identity provider type for preset endpoint configurations
        /// </summary>
        public OAuthProvider Provider
        {
            get => provider;
            set => provider = value;
        }

        /// <summary>
        ///     Get the full authority URL
        /// </summary>
        public string Authority => $"{authorityHost.TrimEnd('/')}/{tenantId}";

        /// <summary>
        ///     Get the authorization endpoint
        /// </summary>
        public string AuthorizationEndpoint
        {
            get
            {
                if (!string.IsNullOrEmpty(customAuthorizationEndpoint))
                    return customAuthorizationEndpoint;

                return provider switch
                {
                    OAuthProvider.MicrosoftEntraId => $"{Authority}/oauth2/v2.0/authorize",
                    OAuthProvider.Google => "https://accounts.google.com/o/oauth2/v2/auth",
                    OAuthProvider.GitHub => "https://github.com/login/oauth/authorize",
                    OAuthProvider.Okta => $"{authorityHost.TrimEnd('/')}/oauth2/v1/authorize",
                    OAuthProvider.Auth0 => $"{authorityHost.TrimEnd('/')}/authorize",
                    OAuthProvider.Custom => customAuthorizationEndpoint,
                    _ => $"{Authority}/oauth2/v2.0/authorize"
                };
            }
        }

        /// <summary>
        ///     Get the token endpoint
        /// </summary>
        public string TokenEndpoint
        {
            get
            {
                if (!string.IsNullOrEmpty(customTokenEndpoint))
                    return customTokenEndpoint;

                return provider switch
                {
                    OAuthProvider.MicrosoftEntraId => $"{Authority}/oauth2/v2.0/token",
                    OAuthProvider.Google => "https://oauth2.googleapis.com/token",
                    OAuthProvider.GitHub => "https://github.com/login/oauth/access_token",
                    OAuthProvider.Okta => $"{authorityHost.TrimEnd('/')}/oauth2/v1/token",
                    OAuthProvider.Auth0 => $"{authorityHost.TrimEnd('/')}/oauth/token",
                    OAuthProvider.Custom => customTokenEndpoint,
                    _ => $"{Authority}/oauth2/v2.0/token"
                };
            }
        }

        /// <summary>
        ///     Get the token revocation endpoint
        ///     Returns null if the provider doesn't support token revocation
        /// </summary>
        public string RevocationEndpoint
        {
            get
            {
                if (!string.IsNullOrEmpty(customRevocationEndpoint))
                    return customRevocationEndpoint;

                return provider switch
                {
                    // Microsoft Entra ID doesn't have a standard revocation endpoint
                    // Tokens are invalidated by signing out or changing password
                    OAuthProvider.MicrosoftEntraId => null,
                    OAuthProvider.Google => "https://oauth2.googleapis.com/revoke",
                    // GitHub tokens don't expire and there's no revocation endpoint
                    OAuthProvider.GitHub => null,
                    OAuthProvider.Okta => $"{authorityHost.TrimEnd('/')}/oauth2/v1/revoke",
                    OAuthProvider.Auth0 => $"{authorityHost.TrimEnd('/')}/oauth/revoke",
                    OAuthProvider.Custom => customRevocationEndpoint,
                    _ => null
                };
            }
        }

        /// <summary>
        ///     Check if the provider supports token revocation
        /// </summary>
        public bool SupportsTokenRevocation => !string.IsNullOrEmpty(RevocationEndpoint);

        /// <summary>
        ///     Get scopes as a space-separated string
        /// </summary>
        public string ScopesString => string.Join(" ", scopes);

        /// <summary>
        ///     Validate the configuration
        /// </summary>
        /// <returns>True if valid, false otherwise</returns>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(clientId) &&
                   !string.IsNullOrEmpty(tenantId) &&
                   !string.IsNullOrEmpty(redirectUri) &&
                   scopes != null && scopes.Length > 0 &&
                   !string.IsNullOrEmpty(authorityHost);
        }

        /// <summary>
        ///     Create a default configuration for testing
        /// </summary>
        /// <returns>Default configuration</returns>
        public static OAuthConfiguration CreateDefault()
        {
            return new OAuthConfiguration
            {
                clientId = "your-client-id-here",
                tenantId = "common",
                redirectUri = "http://localhost:8080/callback",
                scopes = new[] { "openid", "profile", "User.Read" },
                usePKCE = true,
                authorityHost = "https://login.microsoftonline.com",
                provider = OAuthProvider.MicrosoftEntraId
            };
        }

        public override string ToString()
        {
            return
                $"OAuth2Config[Provider={provider}, ClientId={clientId}, Tenant={tenantId}, RedirectUri={redirectUri}, Scopes={ScopesString}]";
        }

        #region Provider Presets

        /// <summary>
        ///     Create configuration for Microsoft Entra ID (Azure AD)
        /// </summary>
        /// <param name="clientId">Application client ID</param>
        /// <param name="tenantId">Tenant ID (or "common" for multi-tenant)</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateMicrosoftEntraId(
            string clientId,
            string tenantId = "common",
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.MicrosoftEntraId,
                clientId = clientId,
                tenantId = tenantId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "openid", "profile", "User.Read" },
                authorityHost = "https://login.microsoftonline.com",
                usePKCE = true,
                prompt = "consent"
            };
        }

        /// <summary>
        ///     Create configuration for Google OAuth
        /// </summary>
        /// <param name="clientId">Google OAuth client ID</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateGoogle(
            string clientId,
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.Google,
                clientId = clientId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "openid", "profile", "email" },
                authorityHost = "https://accounts.google.com",
                usePKCE = true,
                prompt = "consent",
                response_mode = "query"
            };
        }

        /// <summary>
        ///     Create configuration for GitHub OAuth
        /// </summary>
        /// <param name="clientId">GitHub OAuth App client ID</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateGitHub(
            string clientId,
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.GitHub,
                clientId = clientId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "read:user", "user:email" },
                authorityHost = "https://github.com",
                usePKCE = false, // GitHub doesn't require PKCE for OAuth Apps
                response_mode = "query"
            };
        }

        /// <summary>
        ///     Create configuration for Okta
        /// </summary>
        /// <param name="clientId">Okta application client ID</param>
        /// <param name="oktaDomain">Okta domain (e.g., "https://your-domain.okta.com")</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateOkta(
            string clientId,
            string oktaDomain,
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.Okta,
                clientId = clientId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "openid", "profile", "email" },
                authorityHost = oktaDomain.TrimEnd('/'),
                usePKCE = true,
                response_mode = "query"
            };
        }

        /// <summary>
        ///     Create configuration for Auth0
        /// </summary>
        /// <param name="clientId">Auth0 application client ID</param>
        /// <param name="auth0Domain">Auth0 domain (e.g., "https://your-tenant.auth0.com")</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateAuth0(
            string clientId,
            string auth0Domain,
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.Auth0,
                clientId = clientId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "openid", "profile", "email" },
                authorityHost = auth0Domain.TrimEnd('/'),
                usePKCE = true,
                response_mode = "query"
            };
        }

        /// <summary>
        ///     Create configuration with custom endpoints
        /// </summary>
        /// <param name="clientId">Application client ID</param>
        /// <param name="authorizationEndpoint">Custom authorization endpoint URL</param>
        /// <param name="tokenEndpoint">Custom token endpoint URL</param>
        /// <param name="redirectUri">Redirect URI</param>
        /// <param name="scopes">Requested scopes</param>
        public static OAuthConfiguration CreateCustom(
            string clientId,
            string authorizationEndpoint,
            string tokenEndpoint,
            string redirectUri = "http://localhost:8080/callback",
            string[] scopes = null)
        {
            return new OAuthConfiguration
            {
                provider = OAuthProvider.Custom,
                clientId = clientId,
                redirectUri = redirectUri,
                scopes = scopes ?? new[] { "openid", "profile" },
                customAuthorizationEndpoint = authorizationEndpoint,
                customTokenEndpoint = tokenEndpoint,
                usePKCE = true,
                response_mode = "query"
            };
        }

        #endregion
    }

    /// <summary>
    ///     Supported OAuth identity providers
    /// </summary>
    public enum OAuthProvider
    {
        /// <summary>
        ///     Microsoft Entra ID (Azure Active Directory)
        /// </summary>
        MicrosoftEntraId = 0,

        /// <summary>
        ///     Google OAuth 2.0
        /// </summary>
        Google = 1,

        /// <summary>
        ///     GitHub OAuth
        /// </summary>
        GitHub = 2,

        /// <summary>
        ///     Okta Identity Platform
        /// </summary>
        Okta = 3,

        /// <summary>
        ///     Auth0 Identity Platform
        /// </summary>
        Auth0 = 4,

        /// <summary>
        ///     Custom OAuth provider with manual endpoint configuration
        /// </summary>
        Custom = 99
    }
}