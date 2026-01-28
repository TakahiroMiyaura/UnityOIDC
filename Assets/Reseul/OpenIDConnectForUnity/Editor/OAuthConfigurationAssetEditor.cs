// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using Com.Reseul.UnityOIDC.OAuth;
using UnityEditor;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Editor
{
    /// <summary>
    ///     Custom Editor for OAuthConfigurationAsset
    ///     Provides organized, user-friendly inspector UI for OAuth configuration
    /// </summary>
    [CustomEditor(typeof(OAuthConfigurationAsset))]
    public class OAuthConfigurationAssetEditor : UnityEditor.Editor
    {
        // Provider Settings
        private SerializedProperty _providerProp;
        private SerializedProperty _authorityHostProp;
        private SerializedProperty _clientIdProp;
        private SerializedProperty _clientSecretProp;
        private SerializedProperty _tenantIdProp;
        private SerializedProperty _redirectUriProp;

        // Scopes & Authentication
        private SerializedProperty _scopesProp;
        private SerializedProperty _usePKCEProp;

        // OAuth Flow Parameters
        private SerializedProperty _responseTypeProp;
        private SerializedProperty _responseModeProp;
        private SerializedProperty _promptProp;

        // Optional Hints
        private SerializedProperty _loginHintProp;
        private SerializedProperty _domainHintProp;
        private SerializedProperty _nonceProp;
        private SerializedProperty _stateProp;
        private SerializedProperty _codeChallengeProp;
        private SerializedProperty _codeChallengeMethodProp;

        // Supported providers (currently only Microsoft Entra ID is verified)
        private static readonly GUIContent[] SupportedProviderLabels = new GUIContent[]
        {
            new GUIContent("Microsoft Entra ID", "Microsoft Entra ID (Azure Active Directory)")
        };
        private static readonly int[] SupportedProviderValues = new int[]
        {
            (int)OAuthProvider.MicrosoftEntraId
        };

        // Foldout states
        private bool _providerSettingsFoldout = true;
        private bool _scopesFoldout = true;
        private bool _oauthFlowFoldout;
        private bool _optionalHintsFoldout;

        private void OnEnable()
        {
            // Provider Settings
            _providerProp = serializedObject.FindProperty("provider");
            _authorityHostProp = serializedObject.FindProperty("authorityHost");
            _clientIdProp = serializedObject.FindProperty("clientId");
            _clientSecretProp = serializedObject.FindProperty("clientSecret");
            _tenantIdProp = serializedObject.FindProperty("tenantId");
            _redirectUriProp = serializedObject.FindProperty("redirectUri");

            // Scopes & Authentication
            _scopesProp = serializedObject.FindProperty("scopes");
            _usePKCEProp = serializedObject.FindProperty("usePKCE");

            // OAuth Flow Parameters
            _responseTypeProp = serializedObject.FindProperty("responseType");
            _responseModeProp = serializedObject.FindProperty("responseMode");
            _promptProp = serializedObject.FindProperty("prompt");

            // Optional Hints
            _loginHintProp = serializedObject.FindProperty("loginHint");
            _domainHintProp = serializedObject.FindProperty("domainHint");
            _nonceProp = serializedObject.FindProperty("nonce");
            _stateProp = serializedObject.FindProperty("state");
            _codeChallengeProp = serializedObject.FindProperty("codeChallenge");
            _codeChallengeMethodProp = serializedObject.FindProperty("codeChallengeMethod");

        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("OAuth Configuration", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // Validation info box
            var configAsset = target as OAuthConfigurationAsset;
            if (configAsset != null && !configAsset.IsValid)
            {
                EditorGUILayout.HelpBox(
                    "Configuration is incomplete. Please fill in all required fields marked with (*).",
                    MessageType.Warning);
                EditorGUILayout.Space(5);
            }

            DrawProviderSettingsSection();
            DrawScopesSection();
            DrawOAuthFlowSection();
            DrawOptionalHintsSection();

            EditorGUILayout.Space(10);

            // Show computed endpoints for reference
            DrawEndpointPreview(configAsset);

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawProviderSettingsSection()
        {
            _providerSettingsFoldout = EditorGUILayout.Foldout(_providerSettingsFoldout,
                "Provider Settings (Required)", true, EditorStyles.foldoutHeader);

            if (_providerSettingsFoldout)
            {
                EditorGUI.indentLevel++;

                // Provider selection - currently only Microsoft Entra ID is supported
                _providerProp.intValue = EditorGUILayout.IntPopup(
                    new GUIContent("Provider", "Currently only Microsoft Entra ID is supported"),
                    _providerProp.intValue,
                    SupportedProviderLabels,
                    SupportedProviderValues);

                DrawRequiredStringField(_authorityHostProp, "Authority Host (*)", "https://login.microsoftonline.com");
                DrawRequiredStringField(_clientIdProp, "Client ID (*)", null);

                EditorGUILayout.PropertyField(_clientSecretProp,
                    new GUIContent("Client Secret",
                        "Required for confidential clients (Web). Leave empty for public clients."));

                DrawRequiredStringField(_tenantIdProp, "Tenant ID (*)", "common");
                DrawRequiredStringField(_redirectUriProp, "Redirect URI (*)", "http://localhost:8080/callback");

                EditorGUI.indentLevel--;
            }
        }

        private void DrawScopesSection()
        {
            _scopesFoldout = EditorGUILayout.Foldout(_scopesFoldout, "Scopes & Authentication", true,
                EditorStyles.foldoutHeader);

            if (_scopesFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_scopesProp,
                    new GUIContent("Scopes", "Default: openid, profile"), true);
                EditorGUILayout.PropertyField(_usePKCEProp,
                    new GUIContent("Use PKCE", "Enable PKCE for enhanced security. Default: true"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawOAuthFlowSection()
        {
            _oauthFlowFoldout = EditorGUILayout.Foldout(_oauthFlowFoldout, "OAuth Flow Parameters", true,
                EditorStyles.foldoutHeader);

            if (_oauthFlowFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_responseTypeProp,
                    new GUIContent("Response Type", "code, id_token, or token. Default: code"));
                EditorGUILayout.PropertyField(_responseModeProp,
                    new GUIContent("Response Mode", "query, fragment, or form_post. Default: query"));
                EditorGUILayout.PropertyField(_promptProp,
                    new GUIContent("Prompt", "login, none, consent, or select_account. Default: consent"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawOptionalHintsSection()
        {
            _optionalHintsFoldout = EditorGUILayout.Foldout(_optionalHintsFoldout, "Optional Hints & Parameters", true,
                EditorStyles.foldoutHeader);

            if (_optionalHintsFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_loginHintProp, new GUIContent("Login Hint"));
                EditorGUILayout.PropertyField(_domainHintProp, new GUIContent("Domain Hint"));
                EditorGUILayout.PropertyField(_nonceProp, new GUIContent("Nonce"));
                EditorGUILayout.PropertyField(_stateProp, new GUIContent("State"));
                EditorGUILayout.PropertyField(_codeChallengeProp, new GUIContent("Code Challenge"));
                EditorGUILayout.PropertyField(_codeChallengeMethodProp, new GUIContent("Code Challenge Method"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawEndpointPreview(OAuthConfigurationAsset configAsset)
        {
            if (configAsset == null || !configAsset.IsValid)
                return;

            var config = configAsset.Configuration;
            if (config == null)
                return;

            EditorGUILayout.LabelField("Computed Endpoints (Read-only)", EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            EditorGUI.BeginDisabledGroup(true);

            EditorGUILayout.TextField("Authorization", config.AuthorizationEndpoint);
            EditorGUILayout.TextField("Token", config.TokenEndpoint);

            var revocationEndpoint = config.RevocationEndpoint;
            EditorGUILayout.TextField("Revocation",
                string.IsNullOrEmpty(revocationEndpoint) ? "(not supported)" : revocationEndpoint);

            EditorGUI.EndDisabledGroup();
            EditorGUI.indentLevel--;
        }

        private void DrawRequiredStringField(SerializedProperty prop, string label, string defaultHint)
        {
            if (prop == null) return;

            var isEmpty = string.IsNullOrEmpty(prop.stringValue);

            if (isEmpty)
            {
                GUI.backgroundColor = new Color(1f, 0.85f, 0.85f);
            }

            var tooltip = defaultHint != null ? $"Required. Default: {defaultHint}" : "Required";
            EditorGUILayout.PropertyField(prop, new GUIContent(label, tooltip));

            GUI.backgroundColor = Color.white;
        }
    }
}
