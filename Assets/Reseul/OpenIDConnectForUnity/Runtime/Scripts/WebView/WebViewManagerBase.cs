// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using UnityEngine;
using UnityEngine.Events;

namespace Com.Reseul.UnityOIDC.WebView
{
    /// <summary>
    ///     Abstract base class for WebView implementations used for OAuth authentication
    ///     Provides a common interface for opening and managing authentication web pages
    /// </summary>
    public abstract class WebViewManagerBase : MonoBehaviour
    {
        /// <summary>
        ///     Event fired when a callback URL is received from the OAuth provider
        /// </summary>
        public UnityEvent<string> OnCallback;

        /// <summary>
        ///     Event fired when an error occurs in the WebView
        /// </summary>
        public UnityEvent<string> OnError;

        /// <summary>
        ///     Event fired when a page finishes loading in the WebView
        /// </summary>
        public UnityEvent<string> OnLoad;

        /// <summary>
        ///     Event fired when the WebView starts loading a page
        /// </summary>
        public UnityEvent<string> OnStarted;

        private void Start()
        {
            Initialize();
        }

        /// <summary>
        ///     Close the WebView and clean up resources
        /// </summary>
        public abstract void Close();

        /// <summary>
        ///     Open the specified URL in the WebView
        /// </summary>
        /// <param name="url">The URL to open</param>
        public abstract void Open(string url);

        /// <summary>
        ///     Initialize the WebView component
        /// </summary>
        public abstract void Initialize();
    }
}