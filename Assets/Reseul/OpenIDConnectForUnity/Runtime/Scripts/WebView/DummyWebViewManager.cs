// Copyright (c) 2026 Takahiro Miyaura
// Released under the Boost Software License 1.0
// https://opensource.org/license/bsl-1-0

using UnityEngine;

namespace Com.Reseul.UnityOIDC.WebView
{
    public class DummyWebViewManager : WebViewManagerBase
    {
        private void Start()
        {
        }

        // Update is called once per frame
        private void Update()
        {
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        public override void Close()
        {
        }

        public override void Open(string url)
        {
            Debug.Log("Open URL: " + url);
        }

        public override void Initialize()
        {
        }
    }
}