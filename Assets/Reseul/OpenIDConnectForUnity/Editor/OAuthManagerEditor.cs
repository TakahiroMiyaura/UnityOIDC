// Copyright (c) 2025 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using Com.Reseul.UnityOIDC.OAuth;
using UnityEditor;
using UnityEngine;

namespace Com.Reseul.UnityOIDC.Editor
{
    /// <summary>
    ///     Custom Editor for OAuthManager component
    ///     Provides organized, user-friendly inspector UI
    /// </summary>
    [CustomEditor(typeof(OAuthManager))]
    public class OAuthManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty _configurationAssetProp;
        private SerializedProperty _webViewProp;
        private SerializedProperty _isCloseWebviewWhenGetAuthorizationCodeProp;
        private SerializedProperty _useSecureStorageProp;
        private SerializedProperty _autoSaveTokensProp;
        private SerializedProperty _autoRestoreSessionProp;
        private SerializedProperty _autoRefreshTokensProp;
        private SerializedProperty _revokeTokensOnSignOutProp;
        private SerializedProperty _enableBackgroundRefreshProp;
        private SerializedProperty _refreshBeforeExpirationMinutesProp;
        private SerializedProperty _backgroundCheckIntervalSecondsProp;

        // Foldout states
        private bool _webViewSettingsFoldout = true;
        private bool _tokenStorageSettingsFoldout = true;
        private bool _tokenRevocationSettingsFoldout;
        private bool _backgroundRefreshSettingsFoldout;

        private void OnEnable()
        {
            _configurationAssetProp = serializedObject.FindProperty("configurationAsset");
            _webViewProp = serializedObject.FindProperty("webView");
            _isCloseWebviewWhenGetAuthorizationCodeProp =
                serializedObject.FindProperty("isCloseWebviewWhenGetAuthorizationCode");
            _useSecureStorageProp = serializedObject.FindProperty("useSecureStorage");
            _autoSaveTokensProp = serializedObject.FindProperty("autoSaveTokens");
            _autoRestoreSessionProp = serializedObject.FindProperty("autoRestoreSession");
            _autoRefreshTokensProp = serializedObject.FindProperty("autoRefreshTokens");
            _revokeTokensOnSignOutProp = serializedObject.FindProperty("revokeTokensOnSignOut");
            _enableBackgroundRefreshProp = serializedObject.FindProperty("enableBackgroundRefresh");
            _refreshBeforeExpirationMinutesProp = serializedObject.FindProperty("refreshBeforeExpirationMinutes");
            _backgroundCheckIntervalSecondsProp = serializedObject.FindProperty("backgroundCheckIntervalSeconds");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("OAuth Manager", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // OAuth Configuration Asset
            DrawConfigurationAssetSection();

            EditorGUILayout.Space(10);

            // Other settings
            DrawWebViewSettingsSection();
            DrawTokenStorageSettingsSection();
            DrawTokenRevocationSettingsSection();
            DrawBackgroundRefreshSettingsSection();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawConfigurationAssetSection()
        {
            EditorGUILayout.LabelField("OAuth2 Configuration", EditorStyles.boldLabel);

            EditorGUI.indentLevel++;

            // Configuration Asset field
            EditorGUILayout.PropertyField(_configurationAssetProp,
                new GUIContent("Configuration Asset",
                    "Reference to the OAuth Configuration Asset. Create one via Assets > Create > UnityOIDC > OAuth Configuration"));

            // Show warning if not assigned
            if (_configurationAssetProp.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox(
                    "No OAuth Configuration Asset assigned.\n" +
                    "Create one via: Assets > Create > UnityOIDC > OAuth Configuration",
                    MessageType.Warning);

                if (GUILayout.Button("Create New Configuration Asset"))
                {
                    CreateNewConfigurationAsset();
                }
            }
            else
            {
                // Show configuration summary
                var configAsset = _configurationAssetProp.objectReferenceValue as OAuthConfigurationAsset;
                if (configAsset != null)
                {
                    EditorGUILayout.Space(5);
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.LabelField("Provider", configAsset.Provider.ToString());
                    EditorGUILayout.LabelField("Client ID", string.IsNullOrEmpty(configAsset.ClientId) ? "(not set)" : MaskClientId(configAsset.ClientId));
                    EditorGUI.EndDisabledGroup();

                    if (!configAsset.IsValid)
                    {
                        EditorGUILayout.HelpBox(
                            "Configuration is incomplete. Please configure the asset.",
                            MessageType.Warning);
                    }

                    if (GUILayout.Button("Edit Configuration Asset"))
                    {
                        Selection.activeObject = configAsset;
                    }
                }
            }

            EditorGUI.indentLevel--;
        }

        private string MaskClientId(string clientId)
        {
            if (string.IsNullOrEmpty(clientId) || clientId.Length < 8)
                return clientId;

            return clientId.Substring(0, 4) + "..." + clientId.Substring(clientId.Length - 4);
        }

        private void CreateNewConfigurationAsset()
        {
            var path = EditorUtility.SaveFilePanelInProject(
                "Create OAuth Configuration Asset",
                "OAuthConfiguration",
                "asset",
                "Choose a location to save the OAuth Configuration Asset");

            if (string.IsNullOrEmpty(path))
                return;

            var asset = ScriptableObject.CreateInstance<OAuthConfigurationAsset>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            _configurationAssetProp.objectReferenceValue = asset;
            serializedObject.ApplyModifiedProperties();

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private void DrawWebViewSettingsSection()
        {
            _webViewSettingsFoldout = EditorGUILayout.Foldout(_webViewSettingsFoldout, "Web View Settings", true,
                EditorStyles.foldoutHeader);
            if (_webViewSettingsFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_webViewProp, new GUIContent("Web View"));
                EditorGUILayout.PropertyField(_isCloseWebviewWhenGetAuthorizationCodeProp,
                    new GUIContent("Close WebView After Auth", "Close WebView when authorization code is received"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawTokenStorageSettingsSection()
        {
            _tokenStorageSettingsFoldout = EditorGUILayout.Foldout(_tokenStorageSettingsFoldout,
                "Token Storage Settings", true, EditorStyles.foldoutHeader);
            if (_tokenStorageSettingsFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_useSecureStorageProp,
                    new GUIContent("Use Secure Storage", "Enable secure token storage with encryption"));
                EditorGUILayout.PropertyField(_autoSaveTokensProp,
                    new GUIContent("Auto Save Tokens", "Automatically save tokens to storage after authentication"));
                EditorGUILayout.PropertyField(_autoRestoreSessionProp,
                    new GUIContent("Auto Restore Session", "Automatically restore session on startup"));
                EditorGUILayout.PropertyField(_autoRefreshTokensProp,
                    new GUIContent("Auto Refresh Tokens",
                        "Automatically refresh tokens when they are about to expire"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawTokenRevocationSettingsSection()
        {
            _tokenRevocationSettingsFoldout = EditorGUILayout.Foldout(_tokenRevocationSettingsFoldout,
                "Token Revocation Settings", true, EditorStyles.foldoutHeader);
            if (_tokenRevocationSettingsFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_revokeTokensOnSignOutProp,
                    new GUIContent("Revoke Tokens On Sign Out", "Revoke tokens on the server when signing out"));

                EditorGUI.indentLevel--;
            }
        }

        private void DrawBackgroundRefreshSettingsSection()
        {
            _backgroundRefreshSettingsFoldout = EditorGUILayout.Foldout(_backgroundRefreshSettingsFoldout,
                "Background Refresh Settings", true, EditorStyles.foldoutHeader);
            if (_backgroundRefreshSettingsFoldout)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(_enableBackgroundRefreshProp,
                    new GUIContent("Enable Background Refresh", "Enable background token refresh before expiration"));
                EditorGUILayout.PropertyField(_refreshBeforeExpirationMinutesProp,
                    new GUIContent("Refresh Before (Minutes)",
                        "Minutes before token expiration to trigger background refresh"));
                EditorGUILayout.PropertyField(_backgroundCheckIntervalSecondsProp,
                    new GUIContent("Check Interval (Seconds)", "Interval in seconds to check for token expiration"));

                EditorGUI.indentLevel--;
            }
        }
    }
}
