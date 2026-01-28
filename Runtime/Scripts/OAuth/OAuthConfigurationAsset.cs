// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using UnityEngine;

namespace Com.Reseul.UnityOIDC.OAuth
{
    /// <summary>
    ///     ScriptableObject for OAuth2 configuration settings.
    ///     Create configuration assets via Assets > Create > UnityOIDC > OAuth Configuration.
    ///     This allows managing OAuth settings as separate asset files, enabling:
    ///     - Environment-specific configurations (dev/staging/production)
    ///     - Secure credential management via .gitignore
    ///     - Reusable configurations across multiple scenes
    /// </summary>
    [CreateAssetMenu(fileName = "OAuthConfiguration", menuName = "UnityOIDC/OAuth Configuration", order = 1)]
    public class OAuthConfigurationAsset : ScriptableObject
    {
        [Header("Provider Settings")]
        [SerializeField]
        [Tooltip("Identity provider type for preset configurations")]
        private OAuthProvider provider = OAuthProvider.MicrosoftEntraId;

        [SerializeField]
        [Tooltip("The base URL of the identity provider's authority (e.g., https://login.microsoftonline.com)")]
        private string authorityHost = "https://login.microsoftonline.com";

        [SerializeField]
        [Tooltip("The OAuth2 client identifier registered with the identity provider")]
        private string clientId;

        [SerializeField]
        [Tooltip("Client secret for confidential clients. Leave empty for public clients using PKCE.")]
        private string clientSecret = "";

        [SerializeField]
        [Tooltip("The tenant identifier for multi-tenant identity providers (e.g., Azure AD)")]
        private string tenantId = "common";

        [SerializeField]
        [Tooltip("The URI where the authorization server will redirect after authentication")]
        private string redirectUri = "http://localhost:8080/callback";

        [Header("Scopes & Authentication")]
        [SerializeField]
        [Tooltip("Standard OIDC scopes. Add provider-specific scopes as needed (e.g., User.Read for Microsoft).")]
        private string[] scopes = { "openid", "profile" };

        [SerializeField]
        [Tooltip("Enable PKCE (Proof Key for Code Exchange) for enhanced security")]
        private bool usePKCE = true;

        [Header("OAuth Flow Parameters")]
        [SerializeField]
        [Tooltip("code or id_token or token")]
        private string responseType = "code";

        [SerializeField]
        [Tooltip("query or fragment or form_post")]
        private string responseMode = "query";

        [SerializeField]
        [Tooltip("login or none or consent or select_account")]
        private string prompt = "consent";

        [Header("Optional Hints & Parameters")]
        [SerializeField]
        [Tooltip("A hint to pre-populate the username field in the login form")]
        private string loginHint = "";

        [SerializeField]
        [Tooltip("A hint to accelerate user selection to a specific domain or tenant")]
        private string domainHint = "";

        [SerializeField]
        [Tooltip("A unique value to associate the request with the response for replay protection")]
        private string nonce = "";

        [SerializeField]
        [Tooltip("A value used to maintain state between the request and callback for CSRF protection")]
        private string state = "";

        [SerializeField]
        [Tooltip("plain only. On select S256, BASE64URL-ENCODE(SHA256(ASCII(code_verifier)))")]
        private string codeChallenge;

        [SerializeField]
        [Tooltip("plain or S256")]
        private string codeChallengeMethod;

        [Header("Custom Endpoints (for Custom Provider)")]
        [SerializeField]
        [Tooltip("Custom authorization endpoint URL. Leave empty to use default.")]
        private string customAuthorizationEndpoint = "";

        [SerializeField]
        [Tooltip("Custom token endpoint URL. Leave empty to use default.")]
        private string customTokenEndpoint = "";

        [SerializeField]
        [Tooltip("Custom revocation endpoint URL. Leave empty to use default.")]
        private string customRevocationEndpoint = "";

        /// <summary>
        ///     Cached OAuthConfiguration instance
        /// </summary>
        private OAuthConfiguration _cachedConfiguration;

        /// <summary>
        ///     Get an OAuthConfiguration instance from this asset's settings.
        ///     The configuration is cached and reused unless the asset is modified.
        /// </summary>
        public OAuthConfiguration Configuration
        {
            get
            {
                if (_cachedConfiguration == null)
                {
                    _cachedConfiguration = CreateConfiguration();
                }
                return _cachedConfiguration;
            }
        }

        /// <summary>
        ///     The identity provider type
        /// </summary>
        public OAuthProvider Provider => provider;

        /// <summary>
        ///     The OAuth2 client identifier
        /// </summary>
        public string ClientId => clientId;

        /// <summary>
        ///     Check if configuration is valid
        /// </summary>
        public bool IsValid => Configuration.IsValid();

        /// <summary>
        ///     Create a new OAuthConfiguration instance from the asset settings
        /// </summary>
        private OAuthConfiguration CreateConfiguration()
        {
            var config = new OAuthConfiguration
            {
                Provider = provider,
                AuthorityHost = authorityHost,
                ClientId = clientId,
                ClientSecret = clientSecret,
                TenantId = tenantId,
                RedirectUri = redirectUri,
                Scopes = scopes,
                UsePKCE = usePKCE,
                ResponseType = responseType,
                ResponseMode = responseMode,
                Prompt = prompt,
                LoginHint = loginHint,
                DomainHint = domainHint,
                Nonce = nonce,
                State = state,
                CodeChallenge = codeChallenge,
                CodeChallengeMethod = codeChallengeMethod,
                CustomAuthorizationEndpoint = customAuthorizationEndpoint,
                CustomTokenEndpoint = customTokenEndpoint,
                CustomRevocationEndpoint = customRevocationEndpoint
            };

            return config;
        }

        /// <summary>
        ///     Clear the cached configuration.
        ///     Call this after modifying the asset to ensure fresh configuration is used.
        /// </summary>
        public void ClearCache()
        {
            _cachedConfiguration = null;
        }

        /// <summary>
        ///     Called when the ScriptableObject is loaded or values are changed in the Inspector
        /// </summary>
        private void OnValidate()
        {
            // Clear cache when values change in the Inspector
            _cachedConfiguration = null;
        }

        /// <summary>
        ///     Create a configuration asset programmatically for a specific provider
        /// </summary>
        public static OAuthConfigurationAsset CreateInstance(OAuthProvider providerType)
        {
            var asset = ScriptableObject.CreateInstance<OAuthConfigurationAsset>();
            asset.provider = providerType;

            // Set provider-specific defaults
            switch (providerType)
            {
                case OAuthProvider.MicrosoftEntraId:
                    asset.authorityHost = "https://login.microsoftonline.com";
                    asset.scopes = new[] { "openid", "profile", "User.Read" };
                    break;

                case OAuthProvider.Google:
                    asset.authorityHost = "https://accounts.google.com";
                    asset.scopes = new[] { "openid", "profile", "email" };
                    break;

                case OAuthProvider.GitHub:
                    asset.authorityHost = "https://github.com";
                    asset.scopes = new[] { "read:user", "user:email" };
                    asset.usePKCE = false;
                    break;

                case OAuthProvider.Okta:
                    asset.scopes = new[] { "openid", "profile", "email" };
                    break;

                case OAuthProvider.Auth0:
                    asset.scopes = new[] { "openid", "profile", "email" };
                    break;
            }

            return asset;
        }
    }
}
